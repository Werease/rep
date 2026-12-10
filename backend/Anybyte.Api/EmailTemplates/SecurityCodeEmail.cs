using Anybyte.Contracts;
using System.Net;

namespace Anybyte.EmailTemplates;

public static class SecurityCodeEmail
{
    public static EmailContent Create(string purpose, string code)
    {
        if (code.Length != 6 || code.Any(c => c is < '0' or > '9'))
            throw new ArgumentException("A security email requires a six-digit code.", nameof(code));
        var (subject, heading, description, action) = purpose switch
        {
            "recover-password" => ("Код восстановления пароля", "Восстановление пароля", "Введите код в форме восстановления Anybyte, затем задайте новый пароль.", "восстановления пароля"),
            "register" => ("Добро пожаловать в Anybyte", "Добро пожаловать в Anybyte.", "Подтвердите почту этим кодом, чтобы завершить регистрацию и начать работу с проектами.", "завершения регистрации"),
            "login" => ("Код для входа", "С возвращением.", "Введите этот код в открытом окне Anybyte, чтобы войти в аккаунт.", "входа"),
            "change-password" => ("Подтвердите смену пароля", "Новый пароль. Тот же вы.", "Подтвердите смену пароля: введите код в настройках безопасности Anybyte.", "смены пароля"),
            "change-email-old" => ("Подтвердите смену почты", "Меняете почту?", "Сначала подтвердите текущий адрес. После этого мы отправим отдельный код на новую почту.", "подтверждения смены почты"),
            "change-email-new" => ("Подтвердите новую почту", "Новый адрес для ваших идей.", "Остался один шаг: введите код в Anybyte, чтобы подтвердить новую почту аккаунта.", "подтверждения новой почты"),
            "enrol-confirm" => ("Подтвердите вашу почту", "Давайте познакомимся.", "Подтвердите адрес электронной почты, чтобы завершить вход и продолжить работу в Anybyte.", "подтверждения почты"),
            _ => throw new ArgumentOutOfRangeException(nameof(purpose), "Unsupported security email purpose.")
        };
        var title = WebUtility.HtmlEncode(heading);
        var intro = WebUtility.HtmlEncode(description);
        var preheader = WebUtility.HtmlEncode(subject + ". Код действует 10 минут.");
        var text = $"Anybyte\n\n{heading}\n{description}\n\nКод для {action}: {code}\nДействует 10 минут. Новый код отменяет предыдущий.\n\nНикому не сообщайте код, в том числе людям, которые представляются поддержкой.\nЕсли вы не запрашивали это действие, просто проигнорируйте письмо.\n\nAnybyte — код с продолжением\nhttps://any-byte.ru\nПисьмо отправлено автоматически. Отвечать на него не нужно.";
        var html = $$"""
            <!doctype html>
            <html lang="ru">
            <head>
              <meta charset="utf-8">
              <meta name="viewport" content="width=device-width, initial-scale=1">
              <meta name="color-scheme" content="light">
              <title>{{WebUtility.HtmlEncode(subject)}} — Anybyte</title>
              <style>
                body, table, td, p, a { -webkit-text-size-adjust:100%; -ms-text-size-adjust:100%; }
                table { border-collapse:collapse; mso-table-lspace:0; mso-table-rspace:0; }
                @media only screen and (max-width:620px) {
                  .outer { padding:24px 12px !important; }
                  .content { padding:28px 24px 32px !important; }
                  .headline { font-size:28px !important; line-height:34px !important; }
                  .code { font-size:38px !important; letter-spacing:6px !important; }
                }
              </style>
            </head>
            <body style="margin:0;padding:0;width:100%;background-color:#F7F8FC;color:#101629;font-family:Arial,Helvetica,sans-serif;">
              <div style="display:none;font-size:1px;line-height:1px;max-height:0;max-width:0;opacity:0;overflow:hidden;mso-hide:all;">{{preheader}}</div>
              <table role="presentation" width="100%" bgcolor="#F7F8FC"><tr><td align="center" class="outer" style="padding:48px 20px;">
                <!--[if mso]><table role="presentation" width="600"><tr><td><![endif]-->
                <table role="presentation" width="600" style="width:100%;max-width:600px;">
                  <tr><td style="padding:0 8px 24px;">
                    <table role="presentation"><tr>
                      <td width="48" style="width:48px;vertical-align:middle;"><img src="cid:{{EmailLogo.ContentId}}" width="42" height="28" alt="ab" style="display:block;border:0;width:42px;height:28px;"></td>
                      <td style="font-family:Arial,Helvetica,sans-serif;font-size:28px;font-weight:800;letter-spacing:-1.2px;line-height:34px;color:#101629;">anybyte<span style="color:#315BFF;">.</span></td>
                    </tr></table>
                  </td></tr>
                  <tr><td bgcolor="#FFFFFF" style="background-color:#FFFFFF;border:1px solid #E6E9F1;border-radius:20px;overflow:hidden;">
                    <table role="presentation" width="100%">
                      <tr><td height="5" bgcolor="#315BFF" style="height:5px;background-color:#315BFF;font-size:0;line-height:0;">&nbsp;</td></tr>
                      <tr><td class="content" style="padding:40px 40px 36px;">
                        <p style="margin:0 0 18px;font-size:10px;line-height:16px;font-weight:bold;letter-spacing:1.8px;color:#315BFF;">БЕЗОПАСНОСТЬ АККАУНТА</p>
                        <h1 class="headline" style="margin:0 0 18px;font-size:36px;line-height:42px;letter-spacing:-1.2px;font-weight:800;color:#101629;">{{title}}</h1>
                        <p style="margin:0 0 28px;font-size:15px;line-height:24px;color:#657087;">{{intro}}</p>
                        <table role="presentation" width="100%"><tr><td align="center" bgcolor="#315BFF" style="padding:26px 16px 24px;background-color:#315BFF;border-radius:14px;">
                          <p style="margin:0 0 14px;font-size:10px;line-height:16px;font-weight:bold;letter-spacing:1.8px;color:#FFFFFF;">ВАШ КОД ПОДТВЕРЖДЕНИЯ</p>
                          <div class="code" style="font-family:'Courier New',Courier,monospace;margin:0 0 18px;padding-left:8px;font-size:46px;font-weight:bold;line-height:54px;letter-spacing:8px;white-space:nowrap;color:#FFFFFF;">{{code}}</div>
                          <table role="presentation"><tr><td bgcolor="#B9F36B" style="padding:6px 12px;background-color:#B9F36B;border-radius:6px;font-size:11px;font-weight:bold;line-height:16px;color:#101629;">Действует 10 минут</td></tr></table>
                        </td></tr></table>
                        <p style="margin:16px 0 28px;font-size:12px;line-height:20px;text-align:center;color:#7A8396;">Новый код отменяет предыдущий.</p>
                        <table role="presentation" width="100%"><tr><td style="padding-top:24px;border-top:1px solid #E6E9F1;">
                          <p style="margin:0 0 8px;font-size:13px;line-height:21px;font-weight:bold;color:#101629;">Этот код — только для вас.</p>
                          <p style="margin:0 0 12px;font-size:12px;line-height:20px;color:#657087;">Не передавайте его другим людям, даже если они представляются поддержкой.</p>
                          <p style="margin:0;font-size:12px;line-height:20px;color:#7A8396;">Если вы не запрашивали это действие, просто проигнорируйте письмо.</p>
                        </td></tr></table>
                      </td></tr>
                    </table>
                  </td></tr>
                  <tr><td align="center" style="padding:24px 20px 0;">
                    <p style="margin:0 0 8px;font-size:12px;line-height:20px;color:#657087;">У каждой идеи есть будущее.</p>
                    <p style="margin:0 0 14px;"><a href="https://any-byte.ru" style="font-size:12px;line-height:20px;color:#315BFF;text-decoration:none;">any-byte.ru</a></p>
                    <p style="margin:0;font-size:10px;line-height:17px;color:#8D95A6;">Письмо отправлено автоматически.<br>Отвечать на него не нужно.</p>
                  </td></tr>
                </table>
                <!--[if mso]></td></tr></table><![endif]-->
              </td></tr></table>
            </body>
            </html>
            """;
        return new("Anybyte — " + subject, text, html);
    }
}
