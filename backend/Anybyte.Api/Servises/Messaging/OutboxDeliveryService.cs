using Anybyte.Data;
using Anybyte.Interface;
using Anybyte.Hubs;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace Anybyte.Servises;
public sealed class OutboxDeliveryService(AppDb db, IHubContext<ChatHub> hub) : IOutboxDeliveryService
{
    public async Task DeliverPendingAsync(CancellationToken ct)
    {
        var events = await db.Outbox.OrderBy(x => x.Id).Take(100).ToListAsync(ct);
        foreach (var item in events)
        {
            await hub.Clients.Group($"user:{item.UserId}").SendAsync("refresh", item.Kind, ct);
            db.Outbox.Remove(item);
        }

        if (events.Count > 0)
            await db.SaveChangesAsync(ct);
    }
}
