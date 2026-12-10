using Anybyte.Contracts;
namespace Anybyte.Interface;

public interface ICodeAuditService
{
    Task<CodeAuditResult> AnalyzeAsync(CodeAuditInput input, RepoFacts facts, CancellationToken ct);
}
