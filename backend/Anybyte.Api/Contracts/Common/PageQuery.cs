using System.ComponentModel.DataAnnotations;
namespace Anybyte.Contracts;
public sealed record PageQuery
{
    [Range(1, 100000)] public int Page { get; init; } = 1;
    [Range(1, 100)] public int Size { get; init; } = 50;
    [MaxLength(200)] public string? Q { get; init; }
    public int Offset => (Page - 1) * Size;
}
