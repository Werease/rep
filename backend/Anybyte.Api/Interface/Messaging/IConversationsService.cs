using Anybyte.Contracts;
namespace Anybyte.Interface;
public interface IConversationsService
{
    Task<IReadOnlyList<ConversationResponse>> GetAllAsync();
    Task<ConversationCreatedResponse> CreateAsync(ConversationRequest request);
    Task<ConversationResponse> GetAsync(Guid id);
}
