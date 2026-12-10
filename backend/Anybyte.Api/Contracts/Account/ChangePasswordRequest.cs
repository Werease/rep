using System.ComponentModel.DataAnnotations;
namespace Anybyte.Contracts;
public sealed class ChangePasswordRequest
{
    [MaxLength(128)] public string CurrentPassword { get; set; } = "";
    [Required, StringLength(128, MinimumLength = 10)] public string NewPassword { get; set; } = "";
}
