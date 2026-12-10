using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Anybyte.Models;

[Table("Reports")]
public class Report
{
    [Key]
    [Required]
    [Column("Id")]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    [Column("ReporterId")]
    public Guid ReporterId { get; set; }

    [Column("ProjectId")]
    public Guid? ProjectId { get; set; }

    [Column("MessageId")]
    public Guid? MessageId { get; set; }

    [Required]
    [Column("Reason")]
    public string Reason { get; set; } = "";

    [Required]
    [Column("Status")]
    public string Status { get; set; } = "open";

    [Column("Resolution")]
    public string? Resolution { get; set; }

    [Required]
    [Column("CreatedAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
