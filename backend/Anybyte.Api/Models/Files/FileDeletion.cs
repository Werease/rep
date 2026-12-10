namespace Anybyte.Models;

public sealed class FileDeletion
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? ProjectId { get; set; }
    public string Path { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
