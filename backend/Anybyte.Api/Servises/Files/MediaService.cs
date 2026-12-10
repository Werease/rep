using Anybyte.Contracts;
using Anybyte.Data;
using Anybyte.Exceptions;
using Anybyte.Extensions;
using Anybyte.Interface;
using Anybyte.Models;
using Microsoft.EntityFrameworkCore;
using SkiaSharp;

namespace Anybyte.Servises;
public sealed class MediaService(AppDb db, IAccessService access) : IMediaService
{
    public async Task<MediaUploadResponse> UploadAsync(IFormFile file, CancellationToken cancellationToken)
    {
        var user = await access.GetCurrentUserAsync();
        if (await db.Media.CountAsync(x => x.OwnerId == user.Id) >= 100)
            throw new ApiException(429, "Лимит: 100 изображений на аккаунт");
        if (file.Length > 5 * 1024 * 1024 || file.Length == 0)
            throw new ApiException(400, "Изображение должно быть до 5 МБ");
        await using var stream = file.OpenReadStream();
        var data = await RepositoryInspector.ReadLimited(stream, 5 * 1024 * 1024, cancellationToken);
        if (!(data.Length > 8 && ((data[0] == 0x89 && data[1] == 0x50 && data[2] == 0x4e && data[3] == 0x47) || (data[0] == 0xff && data[1] == 0xd8))))
            throw new ApiException(400, "Принимаются PNG и JPEG");
        using var encoded = SKData.CreateCopy(data);
        using var codec = SKCodec.Create(encoded);
        if (codec == null)
            throw new ApiException(400, "Некорректное изображение");
        if ((long)codec.Info.Width * codec.Info.Height > 20_000_000)
            throw new ApiException(400, "Слишком большое разрешение");
        using var bitmap = SKBitmap.Decode(data);
        if (bitmap == null)
            throw new ApiException(400, "Некорректное изображение");
        var scale = Math.Min(1d, Math.Min(1600d / bitmap.Width, 1200d / bitmap.Height));
        using var resized = bitmap.Resize(new SKImageInfo(Math.Max(1, (int)(bitmap.Width * scale)), Math.Max(1, (int)(bitmap.Height * scale))), new SKSamplingOptions(SKFilterMode.Linear));
        using var image = SKImage.FromBitmap(resized);
        using var jpeg = image.Encode(SKEncodedImageFormat.Jpeg, 85);
        var media = new Media
        {
            OwnerId = user.Id,
            ContentType = "image/jpeg",
            Path = Path.GetFullPath(Path.Combine("App_Data/uploads", Guid.NewGuid() + ".jpg"))
        };
        Directory.CreateDirectory(Path.GetDirectoryName(media.Path)!);
        await File.WriteAllBytesAsync(media.Path, jpeg.ToArray(), cancellationToken);
        db.Media.Add(media);
        await db.SaveChangesAsync();
        return new(media.Id, "/media/" + media.Id);
    }

    public async Task<FileDownload> DownloadAsync(Guid id)
    {
        var media = await db.Media.FindAsync(id);
        if (media == null)
            throw new ApiException(404, "Файл не найден");
        var user = await db.Users.FindAsync(access.UserId);
        var path = "/media/" + id;
        var pub = await db.Users.AnyAsync(x => x.AvatarMediaId == id && !x.Blocked && !x.RegistrationPending)
            || await db.Projects.AnyAsync(x => !x.Deleted && !x.Withdrawn && !x.ModerationHidden && x.Review == "approved" && db.Users.Any(u => u.Id == x.SellerId && !u.Blocked) && (x.Cover == path || x.ScreenshotsJson.Contains(path)));
        if (!pub && media.OwnerId != user?.Id && user?.Staff() != true)
            throw new ApiException(404, "Файл не найден");
        return new FileDownload(media.Path, media.ContentType);
    }
}
