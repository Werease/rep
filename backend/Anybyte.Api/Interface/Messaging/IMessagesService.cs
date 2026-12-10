using Anybyte.Contracts;
namespace Anybyte.Interface;
public interface IMessagesService
{
    Task<IReadOnlyList<MessageResponse>> GetHistoryAsync(Guid id);
    Task<MessageResponse> SendAsync(Guid id, TextRequest request);
    Task AcceptOfferAsync(Guid id);
}
