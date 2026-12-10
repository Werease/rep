namespace Anybyte.Contracts;
public sealed record AdminReportResponse(Guid Id, Guid ReporterId, Guid? ProjectId, Guid? MessageId, string Reason, string Status, string? Resolution, DateTime CreatedAt, string? ReportedMessage);
