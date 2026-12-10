using Anybyte.Contracts;
namespace Anybyte.Interface;
public interface IProfileService
{
    Task<UserResponse> UpdateAsync(ProfileRequest request);
    Task<UserResponse> SetAvatarAsync(IFormFile file, CancellationToken ct);
    Task<UserResponse> RemoveAvatarAsync(CancellationToken ct);
}
