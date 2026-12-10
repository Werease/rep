using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Anybyte.Models;

[Table("Outbox")]
public class OutboxEvent
{
    [Key]
    [Required]
    [Column("Id")]
    public long Id { get; set; }

    [Required]
    [Column("UserId")]
    public Guid UserId { get; set; }

    [Required]
    [Column("Kind")]
    public string Kind { get; set; } = "refresh";

    [Required]
    [Column("CreatedAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
