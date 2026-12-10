using Anybyte.Exceptions;
using Anybyte.Models;
using Anybyte.Serialization;
using System.Text.RegularExpressions;
using Snowball;

namespace Anybyte.Servises;

// Normalize both indexed documents and queries. Never expose raw tsquery syntax to clients.
public static partial class SearchNormalizer
{
    public const int Version = 1;
    private static readonly HashSet<string> StopWords = new(StringComparer.Ordinal)
        { "и", "в", "во", "на", "для", "с", "со", "по", "из", "к", "от", "о", "об", "a", "an", "the", "for", "with" };
    private static readonly Dictionary<string, string> Aliases = new(StringComparer.Ordinal)
    {
        ["c#"] = "csharp", ["c++"] = "cplusplus", [".net"] = "dotnet",
        ["asp.net"] = "aspnet", ["node.js"] = "nodejs", ["node"] = "nodejs",
        ["next.js"] = "nextjs", ["nuxt.js"] = "nuxtjs", ["react.js"] = "react",
        ["reactjs"] = "react", ["vue.js"] = "vue", ["vuejs"] = "vue",
        ["postgres"] = "postgresql", ["golang"] = "go", ["js"] = "javascript", ["ts"] = "typescript"
    };

    [GeneratedRegex(@"(?<![\p{L}\p{N}])(?:asp\.net|node\.js|next\.js|nuxt\.js|react\.js|vue\.js|\.net|c\+\+|c#)(?![\p{L}\p{N}])")]
    private static partial Regex SpecialNames();
    [GeneratedRegex(@"[\p{L}\p{N}]+")]
    private static partial Regex Words();

    public static string Normalize(string text)
    {
        var lower = text.ToLowerInvariant().Replace('ё', 'е');
        lower = SpecialNames().Replace(lower, m => Aliases[m.Value]);
        return string.Join(' ', Words().Matches(lower).Select(m => Aliases.GetValueOrDefault(m.Value, m.Value)));
    }

    public static string Stem(string word)
    {
        // English technology names must not be conflated (Redis, React, etc.).
        if (!word.Any(c => c is >= 'а' and <= 'я')) return word;
        var stemmer = new RussianStemmer { Current = word };
        stemmer.Stem();
        return stemmer.Current;
    }

    public static string Lexemes(string normalized) => " " + string.Join(' ', normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries)
        .Where(w => !StopWords.Contains(w)).Select(Stem).Where(w => w.Length > 0).Distinct()) + " ";

    public static string[] QueryWords(string normalized)
    {
        var words = normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(w => !StopWords.Contains(w)).Distinct().ToArray();
        if (words.Length > 12) throw new ApiException(400, "Укажите не больше 12 слов в поисковом запросе.");
        return words;
    }

    public static void Update(Project project)
    {
        project.SearchTitle = Normalize(project.Title);
        project.SearchTechnologies = Normalize(string.Join(' ', DataJson.Decode(project.StackJson, Array.Empty<string>())
            .Concat(DataJson.Decode(project.LanguagesJson, new Dictionary<string, decimal>()).Keys)));
        project.SearchTitleLexemes = Lexemes(project.SearchTitle);
        project.SearchSummaryLexemes = Lexemes(Normalize(project.Tagline));
        project.SearchTechnologyLexemes = Lexemes(project.SearchTechnologies);
        project.SearchLexemes = Lexemes(project.SearchTitle + " " + project.SearchTechnologies + " " + Normalize(project.Tagline + " " + project.Description));
        project.SearchVersion = Version;
    }
}
