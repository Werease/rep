using Anybyte.Models;
namespace Anybyte.Contracts;
public sealed record MessageResponse(Guid Id, Guid ConversationId, Guid SenderId, string Text, decimal? Offer, bool Accepted, DateTime CreatedAt, DateTime? ReadAt)
{
    public static MessageResponse From(Message m) => new(m.Id, m.ConversationId, m.SenderId, m.Text, m.Offer, m.Accepted, m.CreatedAt, m.ReadAt);
}
