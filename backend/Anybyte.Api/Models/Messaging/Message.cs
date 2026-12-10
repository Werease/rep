using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Anybyte.Models;

[Table("Messages")]
[Index(nameof(ConversationId), nameof(CreatedAt))]
public class Message
{
    [Key]
    [Required]
    [Column("Id")]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    [Column("ConversationId")]
    public Guid ConversationId { get; set; }

    [Required]
    [Column("SenderId")]
    public Guid SenderId { get; set; }

    [Required]
    [Column("Text")]
    public string Text { get; set; } = "";

    [Column("Offer")]
    [Precision(14, 2)]
    public decimal? Offer { get; set; }

    [Required]
    [Column("Accepted")]
    public bool Accepted { get; set; }

    [Required]
    [Column("CreatedAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Column("ReadAt")]
    public DateTime? ReadAt { get; set; }
}
