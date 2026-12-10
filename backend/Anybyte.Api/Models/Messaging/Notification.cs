using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Anybyte.Models;

[Table("Notifications")]
[Index(nameof(UserId), nameof(Read))]
public class Notification
{
    [Key]
    [Required]
    [Column("Id")]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    [Column("UserId")]
    public Guid UserId { get; set; }

    [Required]
    [Column("Text")]
    public string Text { get; set; } = "";

    [Required]
    [Column("Link")]
    public string Link { get; set; } = "/dashboard";

    [Required]
    [Column("Read")]
    public bool Read { get; set; }

    [Required]
    [Column("CreatedAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
