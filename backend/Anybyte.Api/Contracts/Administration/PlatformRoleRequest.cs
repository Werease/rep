using System.ComponentModel.DataAnnotations;

namespace Anybyte.Contracts;

public record PlatformRoleRequest(
    [Required, RegularExpression("^(User|Moderator|Admin|Owner)$")] string Role,
    [Required, RegularExpression("^(User|Moderator|Admin|Owner)$")] string ExpectedRole,
    [Required, MinLength(3), MaxLength(2000)] string Reason);
