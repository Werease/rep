namespace Anybyte.Contracts;
public record CatalogResponse(
    IReadOnlyList<ProjectResponse> Items,
    int Total,
    int Page,
    int PageSize,
    CatalogStats Stats,
    bool TypoFallback = false);
