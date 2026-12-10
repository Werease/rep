using Anybyte.Contracts;
using Anybyte.Data;
using Anybyte.Interface;
using Anybyte.Validation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
namespace Anybyte.Servises;
public sealed class CatalogService(AppDb db, IAccessService access, IProjectMapper mapper, IHttpContextAccessor http) : ICatalogService
{
    public async Task<CatalogResponse> SearchAsync(CatalogQuery filters)
    {
        RequestValidator.Validate(filters);
        var ct = http.HttpContext?.RequestAborted ?? default;
        var visible = db.Projects.AsNoTracking().Where(x => x.Review == "approved" && !x.Withdrawn && !x.Deleted && !x.Sold && !x.ModerationHidden
            && db.Users.Any(u => u.Id == x.SellerId && !u.Blocked && !u.RegistrationPending));
        var query = visible;
        var searching = !string.IsNullOrWhiteSpace(filters.Q);
        var search = SearchNormalizer.Normalize(filters.Q ?? "");
        var words = SearchNormalizer.QueryWords(search);
        if (filters.Seller is Guid seller) query = query.Where(x => x.SellerId == seller);
        if (!string.IsNullOrEmpty(filters.Category)) query = query.Where(x => x.Category == filters.Category);
        if (!string.IsNullOrEmpty(filters.Stage)) query = query.Where(x => x.Stage == filters.Stage);
        var stacks = Terms(filters.Stack);
        var languages = Terms(filters.Language);
        if (stacks.Length > 0) query = query.Where(x => db.ProjectTags.Any(t => t.ProjectId == x.Id && t.Kind == "stack" && stacks.Contains(t.Value)));
        if (languages.Length > 0) query = query.Where(x => db.ProjectTags.Any(t => t.ProjectId == x.Id && t.Kind == "language" && languages.Contains(t.Value)));
        if (filters.Min is decimal min) query = query.Where(x => x.Price >= min);
        if (filters.Max is decimal max) query = query.Where(x => x.Price <= max);
        if (filters.Audit is int score) query = query.Where(x => x.AuditScore >= score);
        if (filters.Featured) query = query.Where(x => x.Featured);
        if (filters.Favorites) query = query.Where(x => db.Favorites.Any(f => f.ProjectId == x.Id && f.UserId == access.UserId));
        var filtered = query;
        if (db.Database.IsSqlite())
            ((SqliteConnection)db.Database.GetDbConnection()).CreateFunction<string, string, bool>("anybyte_typo_match", SearchTypoMatcher.Matches, isDeterministic: true);
        if (searching) query = CatalogSearchQuery.Apply(filtered, words, db.Database.IsNpgsql());
        var total = await query.CountAsync(ct);
        var fuzzy = searching && total == 0 && words.Any(w => w.Length is >= 4 and <= 64);
        await using var searchTransaction = fuzzy && db.Database.IsNpgsql() ? await db.Database.BeginTransactionAsync(ct) : null;
        if (fuzzy)
        {
            if (db.Database.IsNpgsql()) await db.Database.ExecuteSqlRawAsync("SET LOCAL pg_trgm.word_similarity_threshold = 0.2", ct);
            query = CatalogSearchQuery.Apply(filtered, words, db.Database.IsNpgsql(), fuzzy: true);
            total = await query.CountAsync(ct);
        }
        var sort = filters.Sort ?? (searching ? "relevance" : "popular");
        var ordered = sort switch
        {
            "new" => query.OrderByDescending(x => x.CreatedAt),
            "price-asc" => db.Database.IsSqlite() ? query.OrderBy(x => (double)x.Price) : query.OrderBy(x => x.Price),
            "price-desc" => db.Database.IsSqlite() ? query.OrderByDescending(x => (double)x.Price) : query.OrderByDescending(x => x.Price),
            "audit" => query.OrderByDescending(x => x.AuditScore ?? -1),
            "relevance" when searching => query.OrderByDescending(CatalogSearchQuery.Relevance(search, words)).ThenByDescending(x => x.Views),
            _ => query.OrderByDescending(x => x.Views)
        };
        var page = await ordered.ThenBy(x => x.Id).Skip((filters.Page - 1) * filters.Size).Take(filters.Size).ToListAsync(ct);
        var stats = new CatalogStats(await visible.CountAsync(ct), await db.Users.CountAsync(x => !x.Blocked && !x.RegistrationPending, ct),
            await visible.CountAsync(x => x.AuditScore != null, ct));
        var response = new CatalogResponse(await ProjectResponses.MapAsync(db, mapper, page, ct: ct), total, filters.Page, filters.Size, stats, fuzzy && total > 0);
        if (searchTransaction != null) await searchTransaction.CommitAsync(ct);
        return response;
    }
    private static string[] Terms(string? text) => (text ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Select(x => x.ToLowerInvariant()).Distinct().ToArray();
}
