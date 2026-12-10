using System.ComponentModel.DataAnnotations;

namespace Anybyte.Contracts;
public record ReviewRequest(
    string Action,
    [MaxLength(2000)] string? Reason,
    DateTime? ExpectedUpdatedAt);
