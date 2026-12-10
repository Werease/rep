using Anybyte.Data;
using Anybyte.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;
using System.Net;
using System.Text.Json;

namespace Anybyte.GitHub.Tests;

public static class AvatarChecks
{
    public static async Task RunAsync(IServiceProvider services, string origin, Action<bool, string> check)
    {
        using var owner = new BrowserClient(origin);
        await owner.Register("avatar-" + Guid.NewGuid().ToString("N"));
        var userId = (await owner.Session()).GetProperty("user").GetProperty("id").GetGuid();
        using var reader = new BrowserClient(origin);
        await reader.Register("avatar-reader-" + Guid.NewGuid().ToString("N"));
        var readerId = (await reader.Session()).GetProperty("user").GetProperty("id").GetGuid();
        var project = new Project { SellerId = userId, Title = "Public avatar fixture", Review = "approved" };
        var conversation = new Conversation { BuyerId = readerId, SellerId = userId, ProjectId = project.Id };
        await using (var scope = services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            db.Projects.Add(project);
            db.Conversations.Add(conversation);
            await db.SaveChangesAsync();
        }

        async Task CheckReaderAvatar(string? expected, string stage)
        {
            var chats = await reader.Json("/api/conversations");
            var chat = chats.EnumerateArray().Single(x => x.GetProperty("id").GetGuid() == conversation.Id);
            check(chat.GetProperty("other").GetProperty("avatarUrl").GetString() == expected,
                "Another account receives the avatar in the chat list after " + stage);
            var detail = await reader.Json("/api/conversations/" + conversation.Id);
            check(detail.GetProperty("other").GetProperty("avatarUrl").GetString() == expected,
                "Another account receives the avatar in the selected chat after " + stage);
            var listing = await reader.Json("/api/projects/" + project.Id);
            check(listing.GetProperty("seller").GetProperty("avatarUrl").GetString() == expected,
                "Another account receives the seller avatar on the project page after " + stage);
            var listings = await reader.Json("/api/projects?seller=" + userId);
            check(listings.GetProperty("items").EnumerateArray().Single(x => x.GetProperty("id").GetGuid() == project.Id)
                .GetProperty("seller").GetProperty("avatarUrl").GetString() == expected,
                "Another account receives the seller avatar in project lists after " + stage);
        }
        using var anonymous = new HttpClient(new HttpClientHandler { UseProxy = false }) { BaseAddress = new(origin) };
        using var image = new SKBitmap(40, 60);
        image.Erase(SKColors.CornflowerBlue);
        using var encoded = image.Encode(SKEncodedImageFormat.Png, 100);
        var bytes = encoded.ToArray();
        var paths = new HashSet<string>();
        try
        {
            var first = await Upload(owner, origin, "/api/profile/avatar", bytes);
            var firstUrl = first.GetProperty("avatarUrl").GetString()!;
            var firstId = Guid.Parse(firstUrl.Split('/').Last());
            await using (var scope = services.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                var saved = await db.Users.AsNoTracking().SingleAsync(x => x.Id == userId);
                var media = await db.Media.SingleAsync(x => x.Id == firstId);
                paths.Add(media.Path);
                check(saved.AvatarMediaId == firstId && File.Exists(media.Path), "Avatar reference and file persist beyond the upload request");
            }
            using (var response = await anonymous.GetAsync(firstUrl))
            {
                var downloaded = await response.Content.ReadAsByteArrayAsync();
                check(response.StatusCode == HttpStatusCode.OK && response.Content.Headers.ContentType?.MediaType == "image/jpeg"
                    && downloaded[0] == 0xff && downloaded[1] == 0xd8, "Avatar is publicly accessible and re-encoded as JPEG");
            }
            var profile = await owner.Json("/api/users/" + userId);
            check(profile.GetProperty("avatarUrl").GetString() == firstUrl,
                "Public profile exposes the persisted avatar URL");
            await CheckReaderAvatar(firstUrl, "upload");
            using (var http = new HttpClient(new HttpClientHandler { UseProxy = false, CookieContainer = reader.Cookies }) { BaseAddress = new(origin) })
            using (var response = await http.GetAsync(firstUrl))
                check(response.StatusCode == HttpStatusCode.OK, "Another signed-in account can download the avatar image");
            await Upload(owner, origin, "/api/profile/avatar", "not an image"u8.ToArray(), 400);
            await Upload(owner, origin, "/api/profile/avatar", [], 400);
            await Upload(owner, origin, "/api/profile/avatar", new byte[5 * 1024 * 1024 + 1], 400);
            check((await owner.Session()).GetProperty("user").GetProperty("avatarUrl").GetString() == firstUrl,
                "Invalid, empty and oversized uploads preserve the previous avatar");
            using (var unauthenticated = new BrowserClient(origin))
            {
                await Upload(unauthenticated, origin, "/api/profile/avatar", bytes, 401);
                await unauthenticated.Json("/api/profile/avatar", HttpMethod.Delete, expected: 401);
            }
            using (var http = new HttpClient(new HttpClientHandler { UseProxy = false, CookieContainer = owner.Cookies }) { BaseAddress = new(origin) })
            using (var form = Form(bytes))
            using (var response = await http.PostAsync("/api/profile/avatar", form))
                check(response.StatusCode == HttpStatusCode.BadRequest, "Avatar upload requires CSRF protection");

            var second = await Upload(owner, origin, "/api/profile/avatar", bytes);
            var secondUrl = second.GetProperty("avatarUrl").GetString()!;
            var secondId = Guid.Parse(secondUrl.Split('/').Last());
            await CheckReaderAvatar(secondUrl, "replacement");
            using (var response = await anonymous.GetAsync(firstUrl))
                check(response.StatusCode == HttpStatusCode.NotFound, "Replacing an avatar revokes access to the unused old image");
            await using (var scope = services.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                var secondMedia = await db.Media.SingleAsync(x => x.Id == secondId);
                paths.Add(secondMedia.Path);
                check(!await db.Media.AnyAsync(x => x.Id == firstId) && await db.FileDeletions.AnyAsync(x => paths.Contains(x.Path)),
                    "Unused avatar is queued for disk cleanup and no longer consumes upload quota");
                // A saved project may use the same image; replacing its avatar must not remove it.
                db.Projects.Add(new Project { SellerId = userId, Title = "Avatar fixture", Cover = secondUrl });
                await db.SaveChangesAsync();
            }
            var removed = await owner.Json("/api/profile/avatar", HttpMethod.Delete);
            check(removed.GetProperty("avatarUrl").ValueKind == JsonValueKind.Null, "Removing an avatar restores initials in API responses");
            await CheckReaderAvatar(null, "removal");
            await owner.Json("/api/profile/avatar", HttpMethod.Delete);
            await using (var scope = services.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                check(await db.Media.AnyAsync(x => x.Id == secondId), "Removing an avatar preserves images referenced by saved projects");
            }
            using (var response = await anonymous.GetAsync(secondUrl))
                check(response.StatusCode == HttpStatusCode.NotFound, "Unpublished project images remain private after avatar removal");
            var privateMedia = await Upload(owner, origin, "/api/media", bytes);
            var privateId = privateMedia.GetProperty("id").GetGuid();
            await using (var scope = services.CreateAsyncScope())
                paths.Add((await scope.ServiceProvider.GetRequiredService<AppDb>().Media.SingleAsync(x => x.Id == privateId)).Path);
            using (var response = await anonymous.GetAsync(privateMedia.GetProperty("url").GetString()))
                check(response.StatusCode == HttpStatusCode.NotFound, "Avatar support does not publish unrelated media uploads");
        }
        finally
        {
            await using var scope = services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            var remaining = await db.Media.Where(x => x.OwnerId == userId).ToListAsync();
            foreach (var media in remaining) paths.Add(media.Path);
            await db.Users.Where(x => x.Id == userId).ExecuteUpdateAsync(x => x.SetProperty(u => u.AvatarMediaId, (Guid?)null));
            db.Media.RemoveRange(remaining);
            db.FileDeletions.RemoveRange(await db.FileDeletions.Where(x => paths.Contains(x.Path)).ToListAsync());
            await db.SaveChangesAsync();
            foreach (var path in paths) File.Delete(path);
        }
    }

    private static MultipartFormDataContent Form(byte[] bytes)
    {
        var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent(bytes), "file", "avatar.png");
        return form;
    }

    private static async Task<JsonElement> Upload(BrowserClient browser, string origin, string path, byte[] bytes, int expected = 200)
    {
        var session = await browser.Session();
        using var http = new HttpClient(new HttpClientHandler { UseProxy = false, CookieContainer = browser.Cookies }) { BaseAddress = new(origin) };
        http.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session.GetProperty("csrf").GetString());
        using var form = Form(bytes);
        using var response = await http.PostAsync(path, form);
        var text = await response.Content.ReadAsStringAsync();
        if ((int)response.StatusCode != expected) throw new Exception($"Avatar upload: {(int)response.StatusCode}, expected {expected}: {text}");
        return text.Length == 0 ? default : JsonDocument.Parse(text).RootElement.Clone();
    }
}
