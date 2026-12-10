using Anybyte.Contracts;
namespace Anybyte.Interface;

public interface IEmailSender
{
    Task SendAsync(string recipient, EmailContent content, CancellationToken ct);
}
