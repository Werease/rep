using Anybyte.Data;
using Microsoft.EntityFrameworkCore;

namespace Anybyte.Servises;
public sealed class FileCleanupService(AppDb db, string? uploadRoot = null)
{
    public async Task RunAsync(CancellationToken ct)
    {
        await db.ProjectViews.Where(x => x.SeenAt < DateTime.UtcNow.AddDays(-1)).ExecuteDeleteAsync(ct);
        var root = Path.GetFullPath(uploadRoot ?? "App_Data/uploads").TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        bool Safe(string path) => Directory.Exists(root)
            && string.Equals(Path.GetDirectoryName(Path.GetFullPath(path)), root.TrimEnd(Path.DirectorySeparatorChar), OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal)
            && !File.GetAttributes(root).HasFlag(FileAttributes.ReparsePoint);
        foreach (var item in await db.FileDeletions.OrderBy(x => x.CreatedAt).Take(100).ToListAsync(ct))
        {
            if (!Safe(item.Path)) continue;
            if (await db.Projects.AnyAsync(x => x.ArchivePath == item.Path, ct) || await db.Media.AnyAsync(x => x.Path == item.Path, ct)) continue;
            if (item.ProjectId != null && await db.Audits.AnyAsync(x => x.ProjectId == item.ProjectId && (x.Status == "queued" || x.Status == "running"), ct)) continue;
            File.Delete(item.Path);
            db.FileDeletions.Remove(item);
        }
        await db.SaveChangesAsync(ct);
        // Only old server-generated uploads are eligible; an in-flight upload cannot be collected.
        if (!Directory.Exists(root)) return;
        foreach (var path in Directory.EnumerateFiles(root).Take(10000))
        {
            ct.ThrowIfCancellationRequested();
            if (!Guid.TryParse(Path.GetFileNameWithoutExtension(path), out _) || File.GetLastWriteTimeUtc(path) > DateTime.UtcNow.AddDays(-1)) continue;
            if (Safe(path) && !await db.Projects.AnyAsync(x => x.ArchivePath == path, ct) && !await db.Media.AnyAsync(x => x.Path == path, ct)
                && !await db.FileDeletions.AnyAsync(x => x.Path == path, ct)) File.Delete(path);
        }
    }
}
