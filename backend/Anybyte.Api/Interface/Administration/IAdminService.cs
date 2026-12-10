using Anybyte.Contracts;
namespace Anybyte.Interface;
public interface IAdminService
{
    Task<AdminOverviewResponse> GetAsync();
    Task ReviewProjectAsync(Guid id, ReviewRequest request);
    Task SetUserBlockAsync(Guid id, UserBlockRequest request);
    Task ChangeUserRoleAsync(Guid id, UserRoleRequest request);
    Task ChangePlatformRoleAsync(Guid id, PlatformRoleRequest request);
    Task ResolveReportAsync(Guid id, ReasonRequest request);
    Task CloseSupportAsync(Guid id);
}
