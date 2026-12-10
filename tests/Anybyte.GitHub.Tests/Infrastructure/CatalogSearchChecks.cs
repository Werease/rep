using System.Text.Json;
using Anybyte.Data;
using Anybyte.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Anybyte.GitHub.Tests;

public static class CatalogSearchChecks
{
    public static async Task RunAsync(IServiceProvider services, string origin, Action<bool, string> check)
    {
        using var guest = new BrowserClient(origin);
        var owner = new User { Email = "search-" + Guid.NewGuid() + "@example.test", Name = "Search fixture" };
        Project Make(string title, string description = "", int views = 0) => new()
        {
            SellerId = owner.Id, Title = title, Description = description, Review = "approved", Views = views,
            Price = 500, Source = "demo", Stage = "MVP", Category = "SaaS"
        };
        var exact = Make("React");
        var title = Make("React кабинет");
        var technology = Make("Рабочее место"); technology.StackJson = "[\"React\",\"PostgreSQL\",\"Node.js\",\".NET\"]"; technology.LanguagesJson = "{\"C#\":100}";
        var summary = Make("Инструменты"); summary.Tagline = "React для команд";
        var description = Make("Другое приложение", "Разработано на React", 900);
        var books = Make("Продажа книг", "Учет товаров и авторов");
        var cpp = Make("Движок"); cpp.LanguagesJson = "{\"C++\":100}";
        var hidden = Make("React скрытый", views: 10000); hidden.ModerationHidden = true;
        var deleted = Make("React удаленный"); deleted.Deleted = true;
        var sold = Make("React проданный"); sold.Sold = true;
        var pending = Make("React ожидает"); pending.Review = "pending";
        var withdrawn = Make("React снятый"); withdrawn.Withdrawn = true;
        var blockedOwner = new User { Name = "Blocked search", Email = Guid.NewGuid() + "@example.test", Blocked = true };
        var blocked = Make("React блокировка"); blocked.SellerId = blockedOwner.Id;
        await using (var scope = services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            db.Users.AddRange(owner, blockedOwner);
            db.Projects.AddRange(exact, title, technology, summary, description, books, cpp, hidden, deleted, sold, pending, withdrawn, blocked);
            await db.SaveChangesAsync();
        }
        Task<JsonElement> Search(string q, string extra = "") => guest.Json("/api/projects?seller=" + owner.Id + "&q=" + Uri.EscapeDataString(q) + extra);
        static Guid[] Ids(JsonElement response) => response.GetProperty("items").EnumerateArray().Select(x => x.GetProperty("id").GetGuid()).ToArray();
        var ranked = await Search("REACT");
        check(Ids(ranked).SequenceEqual(new[] { exact.Id, title.Id, technology.Id, summary.Id, description.Id }),
            "Search defaults to exact title, title terms, technology, summary, then description rather than popularity");
        check(!(ranked.GetProperty("typoFallback").GetBoolean()), "Exact results do not mix in typo-only results");
        check(Ids(await Search("react", "&sort=popular"))[0] == description.Id, "Explicit popularity overrides relevance");
        check(Ids(await Search("книга")).SequenceEqual(new[] { books.Id }) && Ids(await Search("книги авторы")).SequenceEqual(new[] { books.Id }),
            "Russian inflections match across title and body on both database providers");
        check(Ids(await Search("рабочее react")).SequenceEqual(new[] { technology.Id }), "All query terms can match across title and technology");
        foreach (var q in new[] { "postgres", "PostgreSQL", "node.js", "nodejs", ".NET", "dotnet", "C#", "csharp" })
            check(Ids(await Search(q)).SequenceEqual(new[] { technology.Id }), "Technology or language aliases are searchable: " + q);
        check(Ids(await Search("C++")).SequenceEqual(new[] { cpp.Id }), "C++ and C# remain separate technologies");
        check((await Search("C")).GetProperty("total").GetInt32() == 0, "Short tokens are not expanded into unrelated technologies");
        check(Ids(await Search("rea")).Contains(exact.Id), "A final title or technology prefix supports incomplete typing");
        var typo = await Search("raect");
        check(typo.GetProperty("typoFallback").GetBoolean() && Ids(typo).ToHashSet().SetEquals(new[] { exact.Id, title.Id, technology.Id }),
            "Transposed letters find title and technology matches without exposing hidden, sold, deleted or pending projects");
        check(Ids(await Search("reacct", "&stack=react&language=c%23&min=400&max=600&stage=MVP&category=SaaS")).SequenceEqual(new[] { technology.Id }),
            "Typo fallback preserves combined stack, language, price, stage and category filters");
        check((await Search("raect", "&min=501")).GetProperty("total").GetInt32() == 0, "Typo fallback cannot escape a price filter");
        check((await Search("raect", "&favorites=true")).GetProperty("total").GetInt32() == 0, "Anonymous favorites cannot leak fuzzy search candidates");
        var publicTypo = await guest.Json("/api/projects?q=raect");
        check(!Ids(publicTypo).Contains(blocked.Id), "Fuzzy search excludes a blocked seller");
        check((await Search("react zzzzzzzzz")).GetProperty("total").GetInt32() == 0, "Every word remains required during typo fallback");
        foreach (var q in new[] { "!!!", "для и на", "%'|&:*", "zzzzzzzzzz" })
            check((await Search(q)).GetProperty("total").GetInt32() == 0, "Nonmatching, punctuation or stopword-only input does not return the entire catalog: " + q);
        await guest.Json("/api/projects?q=" + Uri.EscapeDataString("one two three four five six seven eight nine ten eleven twelve thirteen"), expected: 400);
        check(true, "Query complexity is bounded before issuing database search");
        var page1 = await Search("react", "&size=2&page=1"); var page2 = await Search("react", "&size=2&page=2");
        check(page1.GetProperty("total").GetInt32() == 5 && !Ids(page1).Intersect(Ids(page2)).Any(), "Relevance pagination has stable totals and disjoint pages");
        await using (var scope = services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            var update = await db.Projects.FindAsync(technology.Id);
            update!.StackJson = "[\"Django\"]"; update.LanguagesJson = "{\"Python\":100}";
            await db.SaveChangesAsync();
            check(Ids(await Search("django python")).SequenceEqual(new[] { technology.Id }) && !Ids(await Search("postgres")).Contains(technology.Id),
                "Editing dependencies replaces the search document instead of retaining stale technology matches");
            // Simulate existing pre-search rows: startup must rebuild them, without removing projects.
            await db.Projects.Where(p => p.Id == books.Id).ExecuteUpdateAsync(s => s.SetProperty(p => p.SearchVersion, 0).SetProperty(p => p.SearchLexemes, ""));
            db.ChangeTracker.Clear();
            await DatabaseMigrations.ApplyAsync(db);
            var version = (await db.Projects.AsNoTracking().SingleAsync(p => p.Id == books.Id)).Version;
            await DatabaseMigrations.ApplyAsync(db);
            check(Ids(await Search("книги")).Contains(books.Id) && (await db.Projects.AsNoTracking().SingleAsync(p => p.Id == books.Id)).Version == version,
                "Search backfill preserves old projects and is idempotent on restart");
        }
    }
}
