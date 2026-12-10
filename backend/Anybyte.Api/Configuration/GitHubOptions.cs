namespace Anybyte.Configuration;

public sealed class GitHubOptions
{
    public string ClientId { get; set; } = "";
    public string ClientSecret { get; set; } = "";
    public string CallbackUrl { get; set; } = "http://localhost:5080/api/github/callback";
    public string AppSlug { get; set; } = "";

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ClientId)
        && !string.IsNullOrWhiteSpace(ClientSecret)
        && Uri.TryCreate(CallbackUrl, UriKind.Absolute, out var uri)
        && (uri.Scheme == "https" || uri.Scheme == "http" && uri.IsLoopback)
        && string.IsNullOrEmpty(uri.UserInfo)
        && string.IsNullOrEmpty(uri.Query) && string.IsNullOrEmpty(uri.Fragment);

    public string? InstallationUrl => System.Text.RegularExpressions.Regex.IsMatch(AppSlug, "^[a-zA-Z0-9-]+$")
        ? $"https://github.com/apps/{AppSlug}/installations/new" : null;
}
