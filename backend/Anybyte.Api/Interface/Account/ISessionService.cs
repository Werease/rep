using Anybyte.Contracts;
using Anybyte.Models;
namespace Anybyte.Interface;
public interface ISessionService
{
    Task<SessionResponse> GetAsync();
    Task SignInAsync(User user, bool emailFactor = false, string method = "password");
    Task SignOutAsync();
}
