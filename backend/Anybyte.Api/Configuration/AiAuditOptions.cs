namespace Anybyte.Configuration;

public sealed class AiAuditOptions
{
    public const string SupportedProvider = "Selectel";
    public const string ProviderDisplayName = "Selectel Token Factory";
    // Explicit opt-in prevents legacy API credentials from being sent to another provider.
    public string Provider { get; set; } = "";
    public bool Enabled { get; set; }
    public string ApiKey { get; set; } = "";
    public string Model { get; set; } = "";
    public int MaxSourceCharacters { get; set; } = 160000;
    public int MaxRequests { get; set; } = 4;
    public int MaxBatchCharacters { get; set; } = 16000;
    public int RequestTimeoutSeconds { get; set; } = 300;
    public int MaxOutputTokens { get; set; } = 16384;
    public bool DisableThinking { get; set; }
    public string ReasoningEffort { get; set; } = "medium";
    public bool IsQwen3 => Model.StartsWith("qwen3", StringComparison.OrdinalIgnoreCase)
        || Model.Contains("/qwen3", StringComparison.OrdinalIgnoreCase);
    public bool IsConfigured => Enabled && string.Equals(Provider, SupportedProvider, StringComparison.OrdinalIgnoreCase)
        && !string.IsNullOrWhiteSpace(ApiKey) && !string.IsNullOrWhiteSpace(Model);
    public int RequestLimit => Math.Clamp(MaxRequests, 1, 8);
    public int BatchLimit => Math.Clamp(MaxBatchCharacters, 4000, 40000);
    public int RequestTimeout => Math.Clamp(RequestTimeoutSeconds, 30, 600);
    public int OutputLimit => Math.Clamp(MaxOutputTokens, 1024, 32768);
    public string Effort => ReasoningEffort is "low" or "medium" or "xhigh" ? ReasoningEffort : "medium";
    public int AnalysisBudgetSeconds => Math.Min(2400, RequestLimit * RequestTimeout + 15);
    public int JobBudgetSeconds => AnalysisBudgetSeconds + 60;
    public int LeaseSeconds => JobBudgetSeconds + 60;
    public int SourceLimit => Math.Clamp(MaxSourceCharacters, 1000, Math.Min(320000, RequestLimit * BatchLimit));
}
