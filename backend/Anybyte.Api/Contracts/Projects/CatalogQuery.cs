using System.ComponentModel.DataAnnotations;
namespace Anybyte.Contracts;
public sealed class CatalogQuery : IValidatableObject
{
    [MaxLength(200)] public string? Q { get; init; }
    public Guid? Seller { get; init; }
    [MaxLength(100)] public string? Category { get; init; }
    [MaxLength(100)] public string? Stage { get; init; }
    [MaxLength(500)] public string? Stack { get; init; }
    [MaxLength(500)] public string? Language { get; init; }
    [Range(0, 100000000)] public decimal? Min { get; init; }
    [Range(0, 100000000)] public decimal? Max { get; init; }
    [Range(0, 100)] public int? Audit { get; init; }
    public bool Featured { get; init; }
    public bool Favorites { get; init; }
    [RegularExpression("^(popular|new|price-asc|price-desc|audit|relevance)$")] public string? Sort { get; init; }
    [Range(1, 100000)] public int Page { get; init; } = 1;
    [Range(1, 48)] public int Size { get; init; } = 12;
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (Min > Max) yield return new("Минимальная цена больше максимальной.", [nameof(Min), nameof(Max)]);
    }
}
