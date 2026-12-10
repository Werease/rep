using System.ComponentModel.DataAnnotations;

namespace Anybyte.Contracts;
public record ProfileRequest(
    [Required, MinLength(2), MaxLength(100)] string Name,
    [MaxLength(2000)] string Bio,
    [MaxLength(500)] string Contacts);
