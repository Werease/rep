using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Anybyte.Models;

[Table("Audits")]
[Index(nameof(Status), nameof(CreatedAt))]
public class AuditRun
{
    [Key]
    [Required]
    [Column("Id")]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    [Column("ProjectId")]
    public Guid ProjectId { get; set; }

    [Required]
    [Column("UserId")]
    public Guid UserId { get; set; }

    [Required]
    [Column("Status")]
    public string Status { get; set; } = "queued";

    [Required]
    [Column("AiConsent")]
    public bool AiConsent { get; set; }

    [Required]
    [Column("Attempts")]
    public int Attempts { get; set; }

    [Column("StartedAt")]
    public DateTime? StartedAt { get; set; }

    [Column("CompletedAt")]
    public DateTime? CompletedAt { get; set; }

    [Column("Error")]
    public string? Error { get; set; }

    [Column("ResultJson")]
    public string? ResultJson { get; set; }

    [Required]
    [Column("CreatedAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
