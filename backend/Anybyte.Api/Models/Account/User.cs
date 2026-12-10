using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Anybyte.Models;

[Table("Users")]
[Index(nameof(Email), IsUnique = true)]
[Index(nameof(GitHubId), IsUnique = true)]
public class User
{
    public Guid? AvatarMediaId { get; set; }
    public bool RegistrationPending { get; set; }
    [Key]
    [Required]
    [Column("Id")]
    public Guid Id { get; set; } = Guid.NewGuid();

    [MaxLength(100)]
    [Required]
    [Column("Name")]
    public string Name { get; set; } = "";

    [MaxLength(254)]
    [Required]
    [Column("Email")]
    public string Email { get; set; } = "";

    [Required(AllowEmptyStrings = true)]
    [Column("PasswordHash")]
    public string PasswordHash { get; set; } = "";

    [Required(AllowEmptyStrings = true)]
    [Column("Bio")]
    public string Bio { get; set; } = "";

    [Required(AllowEmptyStrings = true)]
    [Column("Contacts")]
    public string Contacts { get; set; } = "";

    [Required]
    [Column("Role")]
    public string Role { get; set; } = "User";

    [Required]
    [Column("Blocked")]
    public bool Blocked { get; set; }

    [Column("GitHubId")]
    public string? GitHubId { get; set; }

    [Column("GitHubLogin")]
    public string? GitHubLogin { get; set; }

    [Column("ProtectedToken")]
    public string? ProtectedToken { get; set; }

    [Required]
    [Column("DemoGitHub")]
    public bool DemoGitHub { get; set; }

    [Required]
    [Column("CreatedAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
