namespace Anybyte.Contracts;

public sealed record BanResponse(string Reason, DateTime? StartedAt, DateTime? Until)
{
    public static BanResponse From(string reason, DateTime? startedAt, DateTime? until) => new(reason,
        startedAt is DateTime start ? DateTime.SpecifyKind(start, DateTimeKind.Utc) : null,
        until is DateTime end ? DateTime.SpecifyKind(end, DateTimeKind.Utc) : null);
}
