using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Anybyte.Models;

[Table("UserBans")]
public sealed class UserBan
{
    [Key]
    public Guid UserId { get; set; }
    [Required, MaxLength(2000)]
    public string Reason { get; set; } = "";
    public DateTime StartedAt { get; set; }
    public DateTime? Until { get; set; }
}
