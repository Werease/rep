using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Anybyte.Models;

[Table("Media")]
public class Media
{
    [Key]
    [Required]
    [Column("Id")]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    [Column("OwnerId")]
    public Guid OwnerId { get; set; }

    [Required]
    [Column("Path")]
    public string Path { get; set; } = "";

    [Required]
    [Column("ContentType")]
    public string ContentType { get; set; } = "";
}
