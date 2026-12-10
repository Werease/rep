namespace Anybyte.Contracts;
public sealed record EmailFlowResponse(bool RequiresCode, string Purpose, string? MaskedEmail, DateTime ExpiresAt, bool EmailRequired, string Sender);
