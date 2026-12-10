using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Anybyte.Models;

[Table("Blocks")]
[PrimaryKey(nameof(UserId), nameof(BlockedId))]
public class Block
{
    [Required]
    [Column("UserId")]
    public Guid UserId { get; set; }

    [Required]
    [Column("BlockedId")]
    public Guid BlockedId { get; set; }
}
