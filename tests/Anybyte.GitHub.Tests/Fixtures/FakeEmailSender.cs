using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using Anybyte.Exceptions;
using Anybyte.Interface;
using Anybyte.Contracts;

namespace Anybyte.GitHub.Tests;

public sealed class FakeEmailSender : IEmailSender
{
    public sealed record Letter(string Recipient, string Body, string Code, string Subject, string HtmlBody);
    public ConcurrentQueue<Letter> Letters { get; } = new();
    public bool Fail { get; set; }
    public bool PrintFixtureCodes { get; set; }
    public Letter Last => Letters.Last();
    public Task SendAsync(string recipient, EmailContent content, CancellationToken ct)
    {
        if (Fail) throw new ApiException(503, "Simulated SMTP failure");
        var code = Regex.Match(content.TextBody, @"\b[0-9]{6}\b").Value;
        Letters.Enqueue(new(recipient, content.TextBody, code, content.Subject, content.HtmlBody));
        if (PrintFixtureCodes) Console.WriteLine($"SIMULATED MAIL, UI FIXTURE ONLY: {recipient}, code {code}. No SMTP request.");
        return Task.CompletedTask;
    }
}
