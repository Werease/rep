namespace Anybyte.Contracts;
public sealed record SupportResponse(Guid Id, Guid BuyerId, string Subject, string Status, DateTime UpdatedAt, string? BuyerName);
