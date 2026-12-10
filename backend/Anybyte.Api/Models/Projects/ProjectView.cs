namespace Anybyte.Models;
public sealed class ProjectView
{
    public Guid ProjectId { get; set; }
    public string ViewerHash { get; set; } = "";
    public DateTime SeenAt { get; set; }
}
