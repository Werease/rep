using Anybyte.Contracts;
namespace Anybyte.Interface;
public interface IAuthService
{
    Task<object> RegisterAsync(RegisterRequest request);
    Task<object> LoginAsync(LoginRequest request);
    Task<UserResponse> LoginDemoAsync(string persona);
    Task LogoutAsync();
}
