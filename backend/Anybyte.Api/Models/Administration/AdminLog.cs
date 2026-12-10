using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Anybyte.Models;

[Table("AdminLogs")]
public class AdminLog
{
    [Key]
    [Required]
    [Column("Id")]
    public long Id { get; set; }

    [Required]
    [Column("ActorId")]
    public Guid ActorId { get; set; }

    [Required]
    [Column("Action")]
    public string Action { get; set; } = "";

    [Required]
    [Column("Target")]
    public string Target { get; set; } = "";

    [Required(AllowEmptyStrings = true)]
    [Column("Reason")]
    public string Reason { get; set; } = "";

    [Required]
    [Column("CreatedAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
