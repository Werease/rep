using Anybyte.Data;
using Anybyte.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Anybyte.Hubs;
[Authorize]
public class ChatHub(AppDb db) : Hub
{
    public override async Task OnConnectedAsync()
    {
        var user = await db.Users.FindAsync(Context.User!.Id());
        if (user == null || user.Blocked)
        {
            Context.Abort();
            return;
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, $"user:{user.Id}");
        await base.OnConnectedAsync();
    }
}
