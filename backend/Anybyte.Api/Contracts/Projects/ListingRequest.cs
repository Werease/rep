using System.ComponentModel.DataAnnotations;

namespace Anybyte.Contracts;
public record ListingRequest(
    [Required, MinLength(3), MaxLength(120)] string Title,
    [Required, MinLength(10), MaxLength(300)] string Tagline,
    [Required, MinLength(30), MaxLength(20000)] string Description,
    [Range(1, 100000000)] decimal Price,
    [Required] string Category,
    [Required] string Stage,
    [Required, MinLength(1)] string[] Assets,
    [Required] string License,
    [Required] string Dependencies,
    bool RightsConfirmed,
    [Required] string Cover,
    [Required] string[] Screenshots,
    string? DemoUrl);
