using Anybyte.Contracts;
using Anybyte.Models;
using System.Text.Json;

namespace Anybyte.Mappings;
public static class AuditMapper
{
    public static AuditResponse ToResponse(AuditRun run) => new(run.Id, run.ProjectId, run.Status, run.CreatedAt, run.CompletedAt, run.Error, run.Status != "completed" || run.ResultJson == null ? null : JsonDocument.Parse(run.ResultJson).RootElement.Clone());
}
