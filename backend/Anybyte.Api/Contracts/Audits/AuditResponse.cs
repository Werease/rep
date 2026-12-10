using System.Text.Json;

namespace Anybyte.Contracts;
public record AuditResponse(
    Guid Id,
    Guid ProjectId,
    string Status,
    DateTime CreatedAt,
    DateTime? CompletedAt,
    string? Error,
    JsonElement? Result);
