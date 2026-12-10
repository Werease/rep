using Anybyte.Servises;
using MailKit.Net.Smtp;
using MailKit.Security;
using System.Net.Sockets;

namespace Anybyte.GitHub.Tests;

public static class SmtpFailureChecks
{
    public static void Run(Action<bool, string> check)
    {
        const string privateResponse = "PRIVATE-SMTP-PASSWORD recipient@private.example 123456";
        (Exception Error, string Code)[] cases =
        [
            (new MailKit.Security.AuthenticationException(privateResponse), "authentication"),
            (new SmtpCommandException(SmtpErrorCode.UnexpectedStatusCode, (SmtpStatusCode)535, privateResponse), "authentication"),
            (new SslHandshakeException(privateResponse), "tls"),
            (new System.Security.Authentication.AuthenticationException(privateResponse), "tls"),
            (new OperationCanceledException(privateResponse), "timeout"),
            (new TimeoutException(privateResponse), "timeout"),
            (new SocketException((int)SocketError.HostNotFound), "dns"),
            (new SocketException((int)SocketError.TimedOut), "timeout"),
            (new SocketException((int)SocketError.ConnectionRefused), "network"),
            (new SmtpCommandException(SmtpErrorCode.SenderNotAccepted, SmtpStatusCode.MailboxUnavailable, privateResponse), "sender-rejected"),
            (new SmtpCommandException(SmtpErrorCode.RecipientNotAccepted, SmtpStatusCode.MailboxUnavailable, privateResponse), "recipient-rejected"),
            (new SmtpCommandException(SmtpErrorCode.MessageNotAccepted, SmtpStatusCode.TransactionFailed, privateResponse), "message-rejected"),
            (new IOException(privateResponse), "connection-closed"),
            (new Exception(privateResponse), "unexpected")
        ];
        foreach (var (error, code) in cases)
        {
            var failure = SmtpFailure.From(error);
            check(failure.Code == code && !failure.ToString().Contains("PRIVATE-") && !failure.ToString().Contains("recipient@")
                && !failure.Message.Contains("123456"), "SMTP diagnostics classify " + error.GetType().Name + "/" + code + " without leaking provider responses");
        }
    }
}
