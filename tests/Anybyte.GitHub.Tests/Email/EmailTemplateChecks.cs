using Anybyte.EmailTemplates;
using Anybyte.Servises;
using MimeKit;

namespace Anybyte.GitHub.Tests;

public static class EmailTemplateChecks
{
    private static readonly string[] Purposes = ["register", "login", "change-password", "change-email-old", "change-email-new", "enrol-confirm"];

    public static void Run(Action<bool, string> check)
    {
        const string code = "048291";
        foreach (var purpose in Purposes)
        {
            var content = SecurityCodeEmail.Create(purpose, code);
            check(content.TextBody.Contains(code) && content.HtmlBody.Contains(">" + code + "</div>") && !content.Subject.Contains(code),
                "Security email has the same copyable code in HTML and text without exposing it in the subject: " + purpose);
            using var message = EmailMessageFactory.Create("noreply@any-byte.ru", "fixture@example.test", content);
            using var wire = new MemoryStream();
            message.WriteTo(wire);
            wire.Position = 0;
            using var decoded = MimeMessage.Load(wire);
            var logo = decoded.BodyParts.OfType<MimePart>().Single(x => x.ContentId == EmailLogo.ContentId);
            using var png = new MemoryStream();
            logo.Content!.DecodeTo(png);
            check(decoded.Body is Multipart { ContentType.MimeType: "multipart/alternative" }
                && (decoded.HtmlBody ?? "").Contains("cid:" + logo.ContentId) && (decoded.TextBody ?? "").Contains(code)
                && (decoded.HtmlBody ?? "").Contains("БЕЗОПАСНОСТЬ АККАУНТА") && logo.ContentType.MimeType == "image/png"
                && logo.ContentDisposition?.Disposition == "inline" && png.ToArray().AsSpan(0, 8).SequenceEqual(new byte[] {137,80,78,71,13,10,26,10}),
                "MIME round-trip preserves Cyrillic, text fallback and an inline PNG logo: " + purpose);
        }
        check(Purposes.Select(purpose => SecurityCodeEmail.Create(purpose, code).Subject).Distinct().Count() == Purposes.Length,
            "Login, password and email confirmation messages have distinct subjects");
        var rejected = false;
        try { SecurityCodeEmail.Create("login", "<script>"); }
        catch (ArgumentException) { rejected = true; }
        check(rejected, "Email template rejects non-code markup instead of injecting it into HTML");
    }

    public static void WritePreviews(string repositoryRoot)
    {
        var directory = Path.Combine(repositoryRoot, "artifacts", "email-preview");
        Directory.CreateDirectory(directory);
        foreach (var purpose in Purposes)
        {
            // Synthetic preview data only. Real codes and recipients are never exported.
            var content = SecurityCodeEmail.Create(purpose, "048291");
            var html = content.HtmlBody.Replace("cid:" + EmailLogo.ContentId, "data:image/png;base64," + Convert.ToBase64String(EmailLogo.Png.Span));
            File.WriteAllText(Path.Combine(directory, purpose + ".html"), html);
            using var message = EmailMessageFactory.Create("noreply@any-byte.ru", "fixture@example.test", content);
            message.WriteTo(Path.Combine(directory, purpose + ".eml"));
        }
        Console.WriteLine("Synthetic email previews saved to " + directory + ". No email sent.");
    }
}
