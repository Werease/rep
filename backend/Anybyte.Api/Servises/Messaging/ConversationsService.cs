using Anybyte.Contracts;
using Anybyte.Data;
using Anybyte.Exceptions;
using Anybyte.Extensions;
using Anybyte.Interface;
using Anybyte.Mappings;
using Anybyte.Models;
using Microsoft.EntityFrameworkCore;

namespace Anybyte.Servises;
public sealed class ConversationsService(AppDb db, IAccessService access, IHttpContextAccessor http) : IConversationsService
{
    public async Task<IReadOnlyList<ConversationResponse>> GetAllAsync()
    {
        var user = await access.GetCurrentUserAsync();
        var page = RequestPage.Read(http.HttpContext);
        var ct = http.HttpContext?.RequestAborted ?? default;
        var staff = user.Staff();
        var query = db.Conversations.AsNoTracking().Where(x => x.BuyerId == user.Id || x.SellerId == user.Id && (!x.Support || staff));
        if (!string.IsNullOrWhiteSpace(page.Q)) query = query.Where(x => x.Subject.Contains(page.Q)
            || db.Users.Any(u => u.Id == (x.BuyerId == user.Id ? x.SellerId : x.BuyerId) && u.Name.Contains(page.Q)));
        RequestPage.Headers(http.HttpContext, page, await query.CountAsync(ct));
        return await SummariesAsync(query.OrderByDescending(x => x.UpdatedAt).ThenBy(x => x.Id).Skip(page.Offset).Take(page.Size), user.Id, ct);
    }

    private async Task<IReadOnlyList<ConversationResponse>> SummariesAsync(IQueryable<Conversation> query, Guid userId, CancellationToken ct)
    {
        var rows = await query.Select(chat => new {
            Chat = chat,
            Last = db.Messages.Where(m => m.ConversationId == chat.Id).OrderByDescending(m => m.CreatedAt).ThenByDescending(m => m.Id).Select(m => m.Text).FirstOrDefault(),
            Unread = db.Messages.Count(m => m.ConversationId == chat.Id && m.SenderId != userId && m.ReadAt == null),
            Blocked = db.Blocks.Any(b => b.UserId == userId && b.BlockedId == (chat.BuyerId == userId ? chat.SellerId : chat.BuyerId))
        }).ToListAsync(ct);
        var userIds = rows.Select(x => x.Chat.BuyerId == userId ? x.Chat.SellerId : x.Chat.BuyerId).Distinct().ToArray();
        var projectIds = rows.Select(x => x.Chat.ProjectId).Distinct().ToArray();
        var users = await db.Users.AsNoTracking().Where(x => userIds.Contains(x.Id))
            .Select(x => new PublicUserResponse(x.Id, x.Name, x.Bio, x.Contacts, x.GitHubLogin, x.CreatedAt, UserMapper.AvatarUrl(x.AvatarMediaId))).ToDictionaryAsync(x => x.Id, ct);
        var projects = await db.Projects.AsNoTracking().Where(x => projectIds.Contains(x.Id))
            .Select(x => new ProjectPreview(x.Id, x.Title, x.Price, x.Cover)).ToDictionaryAsync(x => x.Id, ct);
        return rows.Select(x => new ConversationResponse(x.Chat.Id, x.Chat.BuyerId, x.Chat.SellerId, x.Chat.ProjectId,
            x.Chat.Support, x.Chat.Subject, x.Chat.Status, x.Chat.UpdatedAt,
            users.GetValueOrDefault(x.Chat.BuyerId == userId ? x.Chat.SellerId : x.Chat.BuyerId),
            x.Chat.ProjectId is Guid id ? projects.GetValueOrDefault(id) : null, x.Last, x.Unread, x.Blocked)).ToArray();
    }

    public async Task<ConversationCreatedResponse> CreateAsync(ConversationRequest request)
    {
        var user = await access.GetCurrentUserAsync();
        Guid sellerId;
        string subject;
        if (request.ProjectId != null)
        {
            var project = await db.Projects.FindAsync(request.ProjectId);
            if (project == null || project.Status != "selling")
                throw new ApiException(404, "Проект недоступен");
            if (project.SellerId == user.Id)
                throw new ApiException(400, "Это ваш проект");
            sellerId = project.SellerId;
            subject = project.Title;
        }
        else
        {
            sellerId = await db.Users.Where(x => (x.Role == "Admin" || x.Role == "Owner") && !x.Blocked)
                .OrderBy(x => x.Role == "Admin" ? 0 : 1).Select(x => x.Id).FirstOrDefaultAsync();
            if (sellerId == Guid.Empty)
                throw new ApiException(503, "Поддержка пока не настроена");
            subject = string.IsNullOrWhiteSpace(request.Subject) ? "Обращение в поддержку" : request.Subject[..Math.Min(120, request.Subject.Length)];
        }

        if (await db.Blocks.AnyAsync(x => x.UserId == user.Id && x.BlockedId == sellerId || x.UserId == sellerId && x.BlockedId == user.Id))
            throw new ApiException(403, "Переписка с этим пользователем недоступна");
        var chat = await db.Conversations.FirstOrDefaultAsync(x => x.BuyerId == user.Id && x.SellerId == sellerId && x.ProjectId == request.ProjectId && (request.ProjectId != null || x.Status == "open"));
        if (chat == null)
        {
            chat = new()
            {
                BuyerId = user.Id,
                SellerId = sellerId,
                ProjectId = request.ProjectId,
                Support = request.ProjectId == null,
                Subject = subject
            };
            db.Conversations.Add(chat);
            await db.SaveChangesAsync();
        }

        return new ConversationCreatedResponse(chat.Id);
    }

    public async Task<ConversationResponse> GetAsync(Guid id)
    {
        var user = await access.GetCurrentUserAsync();
        await access.GetConversationAsync(id, user);
        return (await SummariesAsync(db.Conversations.AsNoTracking().Where(x => x.Id == id), user.Id, http.HttpContext?.RequestAborted ?? default)).Single();
    }
}
