using Anybyte.Contracts;
using Anybyte.Models;
namespace Anybyte.Interface;
public interface IProjectMapper
{
    ProjectResponse ToResponse(Project project, PublicUserResponse? seller, bool owner = false);
}
