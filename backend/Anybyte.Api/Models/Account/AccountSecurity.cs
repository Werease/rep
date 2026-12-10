using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Anybyte.Models;

[Table("AccountSecurity")]
public sealed class AccountSecurity
{
    [Key] public Guid UserId { get; set; }
    public Guid Version { get; set; } = Guid.NewGuid();
    public string? VerifiedEmail { get; set; }
}
