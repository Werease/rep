using Anybyte.Contracts;
using Anybyte.Data;
using Anybyte.Interface;
using Anybyte.Mappings;
using Anybyte.Validation;
using Microsoft.EntityFrameworkCore;

namespace Anybyte.Servises;
public sealed class ProfileService(AppDb db, IAccessService access, IMediaService mediaService) : IProfileService
{
    public async Task<UserResponse> SetAvatarAsync(IFormFile file, CancellationToken ct)
    {
        var user = await access.GetCurrentUserAsync();
        var previousId = user.AvatarMediaId;
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var media = await mediaService.UploadAsync(file, ct);
        user.AvatarMediaId = media.Id;
        await RetireAvatarAsync(previousId, user.Id, ct);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return UserMapper.ToResponse(user);
    }

    public async Task<UserResponse> RemoveAvatarAsync(CancellationToken ct)
    {
        var user = await access.GetCurrentUserAsync();
        var previousId = user.AvatarMediaId;
        user.AvatarMediaId = null;
        await RetireAvatarAsync(previousId, user.Id, ct);
        await db.SaveChangesAsync(ct);
        return UserMapper.ToResponse(user);
    }

    private async Task RetireAvatarAsync(Guid? id, Guid userId, CancellationToken ct)
    {
        if (id == null) return;
        var path = "/media/" + id;
        // Keep images also used by a project, including unpublished projects.
        if (await db.Projects.AnyAsync(x => x.Cover == path || x.ScreenshotsJson.Contains(path), ct)
            || await db.Users.AnyAsync(x => x.Id != userId && x.AvatarMediaId == id, ct)) return;
        var media = await db.Media.SingleOrDefaultAsync(x => x.Id == id && x.OwnerId == userId, ct);
        if (media == null) return;
        db.Media.Remove(media);
        db.FileDeletions.Add(new() { Path = media.Path });
    }

    public async Task<UserResponse> UpdateAsync(ProfileRequest request)
    {
        RequestValidator.Validate(request);
        var user = await access.GetCurrentUserAsync();
        user.Name = request.Name.Trim();
        user.Bio = request.Bio;
        user.Contacts = request.Contacts;
        await db.SaveChangesAsync();
        return UserMapper.ToResponse(user);
    }
}
