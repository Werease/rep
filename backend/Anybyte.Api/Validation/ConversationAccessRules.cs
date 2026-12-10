using Anybyte.Extensions;
using Anybyte.Models;
namespace Anybyte.Validation;
public static class ConversationAccessRules
{
    public static bool Participant(Conversation conversation, User user) => conversation.Support
        ? conversation.BuyerId == user.Id || user.Staff()
        : conversation.BuyerId == user.Id || conversation.SellerId == user.Id;
}
