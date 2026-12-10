using Anybyte.Contracts;
using Anybyte.Exceptions;
using Anybyte.Interface;
using Anybyte.Configuration;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;

namespace Anybyte.Servises;

public sealed class WorkspaceEmailSender(IOptions<EmailOptions> options, ILogger<WorkspaceEmailSender> logger) : IEmailSender
{
    public async Task<bool> CheckConnectionAsync(CancellationToken ct, bool certificateDetails = false)
    {
        var settings = options.Value;
        if (!settings.IsConfigured)
        {
            logger.LogError("SMTP check failed: incomplete Email settings. Host must be smtp.mail.ru, port 465, Enabled=true, with username, app password and sender.");
            return false;
        }
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(20));
        var stage = "connect-tls";
        try
        {
            using var smtp = new SmtpClient { Timeout = 20000 };
            if (certificateDetails) smtp.ServerCertificateValidationCallback = (_, certificate, chain, errors) =>
            {
                // Observe the platform's validation result; never accept an invalid certificate.
                var cert = certificate as X509Certificate2;
                var issuer = certificate == null ? "unavailable" : new string(certificate.Issuer.Where(c => !char.IsControl(c)).Take(200).ToArray());
                logger.LogInformation("SMTP TLS certificate: policy={Policy}; chain={Chain}; issuer={Issuer}; validFrom={From}; validUntil={Until}",
                    errors, string.Join(",", chain?.ChainStatus.Select(x => x.Status.ToString()) ?? []), issuer,
                    cert?.NotBefore.ToUniversalTime(), cert?.NotAfter.ToUniversalTime());
                return certificate != null && errors == SslPolicyErrors.None;
            };
            await smtp.ConnectAsync(settings.Host, settings.Port, SecureSocketOptions.SslOnConnect, timeout.Token);
            stage = "authenticate";
            await smtp.AuthenticateAsync(settings.Username, settings.Password, timeout.Token);
            logger.LogInformation("SMTP check succeeded: TLS and authentication accepted. No email was sent; delivery and sender permissions were not tested.");
            // Disposing the connection after successful authentication avoids a QUIT failure
            // misreporting a successful check. No MAIL FROM, RCPT TO or DATA is sent.
            return true;
        }
        catch (Exception error) when (!ct.IsCancellationRequested)
        {
            LogFailure(error, stage);
            return false;
        }
    }

    private SmtpFailure LogFailure(Exception error, string stage)
    {
        var failure = SmtpFailure.From(error);
        logger.LogWarning("SMTP failed: stage={Stage}; reason={Reason}; status={Status}; type={Type}. {Explanation}",
            stage, failure.Code, failure.Status, error.GetType().Name, failure.Message);
        return failure;
    }

    public async Task SendAsync(string recipient, EmailContent content, CancellationToken ct)
    {
        var settings = options.Value;
        if (!settings.IsConfigured) throw new ApiException(503, "Отправка писем не настроена. Обратитесь в поддержку.");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(20));
        using var message = EmailMessageFactory.Create(settings.From, recipient, content);
        var stage = "connect-tls";
        try
        {
            using var smtp = new SmtpClient { Timeout = 20000 };
            await smtp.ConnectAsync(settings.Host, settings.Port, SecureSocketOptions.SslOnConnect, timeout.Token);
            stage = "authenticate";
            await smtp.AuthenticateAsync(settings.Username, settings.Password, timeout.Token);
            stage = "send";
            await smtp.SendAsync(message, timeout.Token);
            // A QUIT error after the server accepted DATA must not invalidate an issued code.
            // Dispose closes the connection without changing the successful delivery result.
        }
        catch (Exception error) when (!ct.IsCancellationRequested)
        {
            // SMTP errors may include addresses or credentials; never expose or log the raw response.
            throw new ApiException(503, LogFailure(error, stage).Message);
        }
    }
}
