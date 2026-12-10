namespace Anybyte.Contracts;
public sealed record ConversationResponse(Guid Id, Guid BuyerId, Guid SellerId, Guid? ProjectId, bool Support, string Subject, string Status,
    DateTime UpdatedAt, PublicUserResponse? Other, ProjectPreview? Project, string? Last, int Unread, bool Blocked);
