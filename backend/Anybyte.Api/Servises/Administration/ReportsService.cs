using Anybyte.Contracts;
using Anybyte.Data;
using Anybyte.Exceptions;
using Anybyte.Interface;
using Anybyte.Validation;
using Microsoft.EntityFrameworkCore;

namespace Anybyte.Servises;
public sealed class ReportsService(AppDb db, IAccessService access) : IReportsService
{
    public async Task CreateAsync(ReportRequest request)
    {
        RequestValidator.Validate(request);
        var user = await access.GetCurrentUserAsync();
        if ((request.ProjectId == null) == (request.MessageId == null))
            throw new ApiException(400, "Укажите проект или сообщение");
        if (request.MessageId != null)
        {
            var message = await db.Messages.FindAsync(request.MessageId) ?? throw new ApiException(404, "Сообщение не найдено");
            await access.GetConversationAsync(message.ConversationId, user);
        }

        if (request.ProjectId != null && !await db.Projects.AnyAsync(x => x.Id == request.ProjectId && !x.Deleted))
            throw new ApiException(404, "Проект не найден");
        db.Reports.Add(new() { ReporterId = user.Id, ProjectId = request.ProjectId, MessageId = request.MessageId, Reason = request.Reason });
        await db.SaveChangesAsync();
        return;
    }
}
