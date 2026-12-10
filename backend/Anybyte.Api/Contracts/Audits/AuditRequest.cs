using System.ComponentModel.DataAnnotations;

namespace Anybyte.Contracts;
public record AuditRequest(bool AiConsent, bool SourceCodeConsent = false, string? AiProvider = null);
