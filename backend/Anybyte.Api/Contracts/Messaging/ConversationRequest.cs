using System.ComponentModel.DataAnnotations;

namespace Anybyte.Contracts;
public record ConversationRequest(Guid? ProjectId, string? Subject);
