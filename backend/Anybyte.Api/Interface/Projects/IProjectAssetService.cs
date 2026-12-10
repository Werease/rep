using Anybyte.Models;
namespace Anybyte.Interface;
public interface IProjectAssetService
{
    Task VerifyMediaAsync(Project project, User user);
    Task EnsureSourceEditableAsync(Project project);
}
