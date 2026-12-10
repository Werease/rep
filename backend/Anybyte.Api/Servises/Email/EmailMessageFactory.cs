using Anybyte.Contracts;
using Anybyte.EmailTemplates;
using MimeKit;

namespace Anybyte.Servises;

public static class EmailMessageFactory
{
    public static MimeMessage Create(string from, string recipient, EmailContent content)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress("Anybyte", from));
        message.To.Add(MailboxAddress.Parse(recipient));
        message.Subject = content.Subject;
        var body = new BodyBuilder { TextBody = content.TextBody, HtmlBody = content.HtmlBody };
        var logo = body.LinkedResources.Add("anybyte-logo.png", EmailLogo.Png.ToArray(), new ContentType("image", "png"));
        logo.ContentId = EmailLogo.ContentId;
        logo.ContentDisposition = new ContentDisposition(ContentDisposition.Inline);
        message.Body = body.ToMessageBody();
        return message;
    }
}
