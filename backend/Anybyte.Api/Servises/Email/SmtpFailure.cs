using System.Net.Sockets;
using MailKit.Net.Smtp;
using MailKit.Security;

namespace Anybyte.Servises;

// Only fixed messages, enum values and numeric status codes may leave this boundary.
// Provider responses and exception objects can contain addresses or SMTP credentials.
public sealed record SmtpFailure(string Code, string Message, int? Status = null)
{
    public static SmtpFailure From(Exception error)
    {
        var status = error is SmtpCommandException command ? (int?)command.StatusCode : null;
        if (error is MailKit.Security.AuthenticationException or SaslException || status is 534 or 535)
            return new("authentication", "Почтовый сервер отклонил авторизацию. Проверьте пароль приложения, SMTP-доступ и ящик отправителя в настройках сервера.", status);
        if (error is SslHandshakeException or System.Security.Authentication.AuthenticationException)
            return new("tls", "Не удалось установить защищённое соединение с почтовым сервером. Проверьте сертификаты, системное время и сетевую защиту сервера.", status);
        if (error is OperationCanceledException or TimeoutException || error is SocketException { SocketErrorCode: SocketError.TimedOut })
            return new("timeout", "Почтовый сервер не ответил вовремя. Проверьте исходящее подключение к smtp.mail.ru:465.", status);
        if (error is SocketException socket)
            return new(socket.SocketErrorCode is SocketError.HostNotFound or SocketError.NoData or SocketError.TryAgain ? "dns" : "network",
                "Не удалось подключиться к почтовому серверу. Проверьте DNS и исходящее подключение к smtp.mail.ru:465.", status);
        if (error is SmtpCommandException smtp)
            return smtp.ErrorCode switch
            {
                SmtpErrorCode.SenderNotAccepted => new("sender-rejected", "Почтовый сервер отклонил адрес отправителя. Проверьте ящик и домен в VK WorkSpace.", status),
                SmtpErrorCode.RecipientNotAccepted => new("recipient-rejected", "Почтовый сервер отклонил адрес получателя. Проверьте адрес почты.", status),
                _ => new("message-rejected", "Почтовый сервер отклонил письмо. Проверьте ограничения отправки в VK WorkSpace.", status)
            };
        return new(error is IOException or SmtpProtocolException ? "connection-closed" : "unexpected",
            "Не удалось отправить письмо. Повторите попытку позже или обратитесь в поддержку.", status);
    }
}
