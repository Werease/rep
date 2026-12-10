using System.ComponentModel.DataAnnotations;

namespace Anybyte.Contracts;
public record RegisterRequest(
    [Required, EmailAddress, MaxLength(254)] string Email,
    [Required, MinLength(10), MaxLength(128)] string Password,
    [Required, MinLength(2), MaxLength(100)] string Name);
