using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Anybyte.Models;

[Table("Conversations")]
[Index(nameof(BuyerId), nameof(SellerId), nameof(ProjectId), IsUnique = true)]
public class Conversation
{
    [Key]
    [Required]
    [Column("Id")]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    [Column("BuyerId")]
    public Guid BuyerId { get; set; }

    [Required]
    [Column("SellerId")]
    public Guid SellerId { get; set; }

    [Column("ProjectId")]
    public Guid? ProjectId { get; set; }

    [Required]
    [Column("Support")]
    public bool Support { get; set; }

    [Required]
    [Column("Subject")]
    public string Subject { get; set; } = "";

    [Required]
    [Column("Status")]
    public string Status { get; set; } = "open";

    [Required]
    [Column("UpdatedAt")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
