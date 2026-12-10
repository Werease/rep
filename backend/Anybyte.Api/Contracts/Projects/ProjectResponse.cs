namespace Anybyte.Contracts;
public sealed class ProjectResponse
{
    public required Guid Id { get; init; }
    public required Guid SellerId { get; init; }
    public required string Title { get; init; }
    public required string Tagline { get; init; }
    public required string Description { get; init; }
    public required decimal Price { get; init; }
    public required string Category { get; init; }
    public required string Stage { get; init; }
    public required string[] Stack { get; init; }
    public required Dictionary<string, decimal> Languages { get; init; }
    public required string[] Assets { get; init; }
    public required string[] Screenshots { get; init; }
    public required string Cover { get; init; }
    public required string? DemoUrl { get; init; }
    public required string License { get; init; }
    public required string Dependencies { get; init; }
    public required bool RightsConfirmed { get; init; }
    public required string Source { get; init; }
    public required string? Repository { get; init; }
    public required bool PrivateRepository { get; init; }
    public required string? CommitSha { get; init; }
    public required string Status { get; init; }
    public required string Review { get; init; }
    public required string? ReviewReason { get; init; }
    public required bool Featured { get; init; }
    public required int Views { get; init; }
    public required int? AuditScore { get; init; }
    public required DateTime? AuditAt { get; init; }
    public required string AuditSummary { get; init; }
    public required DateTime CodeUpdatedAt { get; init; }
    public required DateTime CreatedAt { get; init; }
    public required DateTime UpdatedAt { get; init; }
    public required PublicUserResponse? Seller { get; init; }
}
