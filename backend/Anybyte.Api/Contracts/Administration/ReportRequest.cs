using System.ComponentModel.DataAnnotations;

namespace Anybyte.Contracts;
public record ReportRequest(
    Guid? ProjectId,
    Guid? MessageId,
    [Required, MinLength(3), MaxLength(2000)] string Reason);
