using System.ComponentModel.DataAnnotations;

namespace Anybyte.Contracts;

public sealed class UserBlockRequest
{
    [Required]
    public bool? Blocked { get; init; }
    [Required]
    public bool? ExpectedBlocked { get; init; }
    [Required, StringLength(2000, MinimumLength = 3)]
    public string Reason { get; init; } = "";
    [Range(1, 525600)]
    public int? DurationMinutes { get; init; }
}
