using Anybyte.Contracts;
using Anybyte.Data;
using Anybyte.Exceptions;
using Anybyte.Interface;
using Anybyte.Models;
using Anybyte.Configuration;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;
using System.Text.Json;

namespace Anybyte.Servises;

public sealed class GitHubTokenService(
    AppDb db, IHttpClientFactory factory, IDataProtectionProvider protection,
    IOptions<GitHubOptions> options) : IGitHubTokenService
{
    private readonly IDataProtector protector = protection.CreateProtector("anybyte.github-token.v1");
    // Serialize refreshes in this single-instance MVP: GitHub rotates refresh tokens on use.
    private static readonly SemaphoreSlim RefreshLock = new(1, 1);
    private GitHubOptions Settings => options.Value;

    public string Protect(GitHubToken token) => protector.Protect(JsonSerializer.Serialize(token));

    private GitHubToken Read(string value)
    {
        try
        {
            var plain = protector.Unprotect(value);
            // Preserve tokens stored by the earlier MVP without changing the database schema.
            return plain.StartsWith('{') ? JsonSerializer.Deserialize<GitHubToken>(plain)!
                : new GitHubToken(plain);
        }
        catch (Exception ex) when (ex is CryptographicException or JsonException)
        {
            throw new ApiException(409, "Не удалось прочитать подключение GitHub. Привяжите аккаунт повторно.");
        }
    }

    public Task<GitHubToken> ExchangeCodeAsync(string code, string verifier, CancellationToken ct) =>
        RequestTokenAsync(new() { ["code"] = code, ["code_verifier"] = verifier,
            ["redirect_uri"] = Settings.CallbackUrl }, ct);

    public async Task<string> GetAccessTokenAsync(User user, CancellationToken ct)
    {
        if (user.ProtectedToken == null)
            throw new ApiException(409, "Привяжите GitHub в профиле.");
        var token = Read(user.ProtectedToken);
        if (token.ExpiresAt == null || token.ExpiresAt > DateTimeOffset.UtcNow.AddMinutes(1))
            return token.AccessToken;

        await RefreshLock.WaitAsync(ct);
        try
        {
            var current = await db.Users.AsNoTracking().SingleAsync(x => x.Id == user.Id, ct);
            if (current.ProtectedToken == null || current.Blocked)
                throw new ApiException(409, "Подключение GitHub отключено. Обновите страницу.");
            token = Read(current.ProtectedToken);
            if (token.ExpiresAt == null || token.ExpiresAt > DateTimeOffset.UtcNow.AddMinutes(1))
            {
                SetTrackedToken(user, current.ProtectedToken);
                return token.AccessToken;
            }
            if (token.RefreshToken == null || token.RefreshExpiresAt <= DateTimeOffset.UtcNow)
                throw new ApiException(409, "Срок доступа GitHub истёк. Привяжите аккаунт повторно.");
            var refreshed = await RequestTokenAsync(new() { ["grant_type"] = "refresh_token",
                ["refresh_token"] = token.RefreshToken }, ct);
            var encrypted = Protect(refreshed);
            var updated = await db.Users.Where(x => x.Id == user.Id && !x.Blocked && x.ProtectedToken == current.ProtectedToken)
                .ExecuteUpdateAsync(set => set.SetProperty(x => x.ProtectedToken, encrypted), ct);
            if (updated == 0)
                throw new ApiException(409, "Подключение GitHub изменилось. Обновите страницу.");
            SetTrackedToken(user, encrypted);
            return refreshed.AccessToken;
        }
        finally { RefreshLock.Release(); }
    }

    private void SetTrackedToken(User user, string value)
    {
        user.ProtectedToken = value;
        // ExecuteUpdate already persisted this field; a later project SaveChanges must not rewrite it.
        var property = db.Entry(user).Property(x => x.ProtectedToken);
        property.OriginalValue = value;
        property.IsModified = false;
    }

    private async Task<GitHubToken> RequestTokenAsync(Dictionary<string, string> fields, CancellationToken ct)
    {
        if (!Settings.IsConfigured)
            throw new ApiException(503, "GitHub App не настроен на сервере.");
        fields["client_id"] = Settings.ClientId;
        fields["client_secret"] = Settings.ClientSecret;
        using var http = factory.CreateClient("github-oauth");
        try
        {
            using var response = await http.PostAsync("https://github.com/login/oauth/access_token", new FormUrlEncodedContent(fields), ct);
            if ((int)response.StatusCode >= 500)
                throw new ApiException(502, "GitHub временно недоступен. Повторите попытку позже.");
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            var root = json.RootElement;
            // Map only known provider codes. Never expose descriptions, response bodies or credentials.
            if (root.TryGetProperty("error", out var error))
                throw TokenError(error.ValueKind == JsonValueKind.String ? error.GetString() : null);
            if (!response.IsSuccessStatusCode)
                throw TokenError(null);
            if (!root.TryGetProperty("access_token", out var access) || string.IsNullOrWhiteSpace(access.GetString()))
                throw new ApiException(409, "GitHub не выдал доступ. Повторите подключение в профиле.");
            string? Text(string key) => root.TryGetProperty(key, out var value) ? value.GetString() : null;
            DateTimeOffset? Expiry(string key) => root.TryGetProperty(key, out var value) && value.TryGetInt32(out var seconds)
                ? DateTimeOffset.UtcNow.AddSeconds(seconds) : null;
            return new(access.GetString()!, Text("refresh_token"), Expiry("expires_in"), Expiry("refresh_token_expires_in"));
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException || ex is OperationCanceledException && !ct.IsCancellationRequested)
        {
            throw new ApiException(502, "Не удалось связаться с GitHub. Повторите попытку позже.");
        }
    }

    private static ApiException TokenError(string? code) => new(409, code switch
    {
        "incorrect_client_credentials" => "GitHub отклонил Client ID или Client Secret. Проверьте полное значение секрета в настройках сервера и перезапустите сервер.",
        "redirect_uri_mismatch" => "Redirect URI не совпадает с настройками GitHub App. Проверьте hostname, порт и путь callback.",
        "bad_verification_code" or "incorrect_code_verifier" => "Код авторизации GitHub истёк или не прошёл проверку. Начните привязку заново из профиля.",
        "bad_refresh_token" or "expired_token" => "Срок доступа GitHub истёк или доступ отозван. Привяжите аккаунт повторно.",
        "unverified_user_email" => "Подтвердите основной email в аккаунте GitHub и повторите подключение.",
        _ => "GitHub не выдал доступ. Повторите подключение в профиле."
    });
}
