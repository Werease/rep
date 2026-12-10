namespace Anybyte.Contracts;
public sealed record AdminLogResponse(long Id, Guid ActorId, string Action, string Target, string Reason, DateTime CreatedAt, string? ActorName);
