using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Anybyte.Models;

[Table("EmailChallenges")]
[Index(nameof(UserId), nameof(CreatedAt))]
public sealed class EmailChallenge
{
    [Key] public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    [MaxLength(40)] public string Purpose { get; set; } = "";
    [MaxLength(254)] public string Email { get; set; } = "";
    public string CodeHash { get; set; } = "";
    public string BrowserHash { get; set; } = "";
    public string CredentialHash { get; set; } = "";
    public string? ProtectedPayload { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? UsedAt { get; set; }
    public int Attempts { get; set; }
}
