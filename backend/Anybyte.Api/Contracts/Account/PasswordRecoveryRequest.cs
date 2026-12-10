using System.ComponentModel.DataAnnotations;

namespace Anybyte.Contracts;

public sealed class PasswordRecoveryRequest
{
    [Required, EmailAddress, MaxLength(254)] public string Email { get; init; } = "";
}
public sealed class RecoveredPasswordRequest
{
    [Required, StringLength(128, MinimumLength = 10)] public string NewPassword { get; init; } = "";
}
