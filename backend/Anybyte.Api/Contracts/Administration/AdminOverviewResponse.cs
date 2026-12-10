namespace Anybyte.Contracts;
public sealed record AdminOverviewResponse(IReadOnlyList<ProjectResponse> Projects, IReadOnlyList<AdminUserResponse> Users,
    IReadOnlyList<AdminReportResponse> Reports, IReadOnlyList<SupportResponse> Support, IReadOnlyList<AdminLogResponse> Logs, AdminStats Stats);
