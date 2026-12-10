using Anybyte.Contracts;
namespace Anybyte.Interface;
public interface IProjectsService
{
    Task<ProjectResponse> GetAsync(Guid id);
    Task<ProjectResponse> CreateAsync(ListingRequest request);
    Task<ProjectResponse> UpdateAsync(Guid id, ListingRequest request);
    Task SubmitAsync(Guid id);
    Task<object> ChangeStateAsync(Guid id, string action);
}
