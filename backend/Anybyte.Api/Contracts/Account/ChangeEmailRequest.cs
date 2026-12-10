using System.ComponentModel.DataAnnotations;
namespace Anybyte.Contracts;
public sealed class ChangeEmailRequest
{
    [MaxLength(128)] public string CurrentPassword { get; set; } = "";
    [Required, EmailAddress, MaxLength(254)] public string Email { get; set; } = "";
}
