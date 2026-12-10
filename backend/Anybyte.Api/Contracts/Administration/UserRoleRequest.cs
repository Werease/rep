using System.ComponentModel.DataAnnotations;

namespace Anybyte.Contracts;

public record UserRoleRequest(
    [Required, RegularExpression("^(User|Moderator)$")] string Role,
    [Required, RegularExpression("^(User|Moderator)$")] string ExpectedRole,
    [Required, MinLength(3), MaxLength(2000)] string Reason);
