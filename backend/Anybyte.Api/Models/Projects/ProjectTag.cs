namespace Anybyte.Models;

public sealed class ProjectTag
{
    public Guid ProjectId { get; set; }
    public string Kind { get; set; } = "";
    public string Value { get; set; } = "";
}
