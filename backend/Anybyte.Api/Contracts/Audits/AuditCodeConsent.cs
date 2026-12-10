namespace Anybyte.Contracts;

// Stored in the existing JSON field while queued; legacy metadata consent never authorizes source upload.
public sealed record AuditCodeConsent(string Scope, DateTime GrantedAt, string? CommitSha, string? ArchivePath)
{
    public const string CurrentScope = "selectel-token-factory-source-code-v1";
}
