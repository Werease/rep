using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Anybyte.Models;

[Table("Favorites")]
[PrimaryKey(nameof(UserId), nameof(ProjectId))]
public class Favorite
{
    [Required]
    [Column("UserId")]
    public Guid UserId { get; set; }

    [Required]
    [Column("ProjectId")]
    public Guid ProjectId { get; set; }
}
