using System.Net.Mail;

namespace Anybyte.Configuration;

public sealed class EmailOptions
{
    public bool Enabled { get; set; }
    public bool RequireGitHubCode { get; set; } = true;
    public string Host { get; set; } = "smtp.mail.ru";
    public int Port { get; set; } = 465;
    public string Username { get; set; } = "noreply@any-byte.ru";
    public string Password { get; set; } = "";
    public string From { get; set; } = "noreply@any-byte.ru";
    public bool IsConfigured => Enabled && Host == "smtp.mail.ru" && Port == 465
        && !string.IsNullOrWhiteSpace(Username) && !string.IsNullOrWhiteSpace(Password)
        && MailAddress.TryCreate(From, out var address) && address.Address == From;
}
