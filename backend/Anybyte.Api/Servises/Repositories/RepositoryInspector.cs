using Anybyte.Contracts;
using Anybyte.Exceptions;
using System.IO.Compression;
using System.Text;
using System.Text.Json;

namespace Anybyte.Servises;
public static class RepositoryInspector
{
    public static async Task<byte[]> ReadLimited(
        Stream stream,
        int limit,
        CancellationToken ct)
    {
        using var output = new MemoryStream();
        var buffer = new byte[32768];
        int n;
        while ((n = await stream.ReadAsync(buffer, ct)) > 0)
        {
            if (output.Length + n > limit)
                throw new ApiException(400, "Файл превышает допустимый размер");
            await output.WriteAsync(buffer.AsMemory(0, n), ct);
        }

        return output.ToArray();
    }

    public static Dictionary<string, decimal> Percent(Dictionary<string, long> bytes)
    {
        var total = bytes.Values.Sum();
        if (total == 0)
            return new();
        var result = bytes.OrderByDescending(x => x.Value).ToDictionary(x => x.Key, x => Math.Round(x.Value * 100m / total, 1));
        result[result.Keys.First()] += 100 - result.Values.Sum();
        return result;
    }

    public static RepoFacts Inspect(byte[] data)
    {
        using var stream = new MemoryStream(data);
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
        if (zip.Entries.Count > 5000)
            throw new ApiException(400, "В архиве больше 5000 файлов");
        long total = 0;
        var langs = new Dictionary<string, long>();
        var stack = new HashSet<string>();
        var paths = new List<string>();
        bool docs = false, tests = false, license = false, lockfile = false, launch = false, secrets = false;
        foreach (var e in zip.Entries)
        {
            var path = e.FullName.Replace('\\', '/');
            if (path.StartsWith('/') || path.Contains(':') || path.Split('/').Any(x => x == "..") || ((e.ExternalAttributes >> 16) & 0xf000) == 0xa000)
                throw new ApiException(400, "Небезопасный путь или символическая ссылка в ZIP");
            total += e.Length;
            if (total > 100 * 1024 * 1024 || e.Length > 10 * 1024 * 1024 || (e.Length > 1024 * 1024 && e.Length / Math.Max(1, e.CompressedLength) > 150))
                throw new ApiException(400, "Превышены лимиты распаковки ZIP");
            var lower = path.ToLowerInvariant();
            var name = Path.GetFileName(lower);
            if (lower.Split('/').Any(x => x is "node_modules" or ".git" or "vendor" or "dist" or "bin" or "obj"))
                continue;
            if (name.EndsWith(".zip") || name.EndsWith(".tar") || name.EndsWith(".gz") || name.EndsWith(".7z"))
                throw new ApiException(400, "Вложенные архивы не поддерживаются");
            if (name.StartsWith(".env") || name.EndsWith(".pem") || name.EndsWith(".key"))
            {
                secrets = true;
                continue;
            }

            if (Extensions.TryGetValue(Path.GetExtension(lower), out var language))
                langs[language] = langs.GetValueOrDefault(language) + e.Length;
            docs |= name.StartsWith("readme");
            tests |= lower.Contains("test") || lower.Contains("spec.");
            license |= name.StartsWith("license") || name.StartsWith("licence");
            lockfile |= name is "package-lock.json" or "yarn.lock" or "pnpm-lock.yaml" or "poetry.lock" or "packages.lock.json";
            launch |= name is "dockerfile" or "docker-compose.yml" or "compose.yaml" || name.EndsWith(".sln");
            paths.Add(path);
            if (e.Length > 1024 * 1024)
                continue;
            if (name == "package.json" || name.EndsWith(".csproj") || name == "requirements.txt" || name == "pyproject.toml" || name == "go.mod" || name == "cargo.toml")
            {
                using var reader = new StreamReader(e.Open(), Encoding.UTF8);
                var text = reader.ReadToEnd();
                if (name == "package.json")
                    try
                    {
                        using var doc = JsonDocument.Parse(text);
                        foreach (var section in new[]
                        {
                            "dependencies",
                            "devDependencies"
                        }

                        )
                            if (doc.RootElement.TryGetProperty(section, out var dep))
                                foreach (var item in dep.EnumerateObject())
                                {
                                    var tech = item.Name switch
                                    {
                                        "react" => "React",
                                        "next" => "Next.js",
                                        "vue" => "Vue",
                                        "nuxt" => "Nuxt",
                                        "express" => "Express",
                                        "@nestjs/core" => "NestJS",
                                        "tailwindcss" => "Tailwind CSS",
                                        "prisma" => "Prisma",
                                        "vite" => "Vite",
                                        "@supabase/supabase-js" => "Supabase",
                                        _ => null
                                    };
                                    if (tech != null)
                                        stack.Add(tech);
                                }
                    }
                    catch (JsonException)
                    {
                    }

                if (name.EndsWith(".csproj"))
                {
                    stack.Add(".NET");
                    if (text.Contains("Web"))
                        stack.Add("ASP.NET Core");
                    if (text.Contains("Npgsql"))
                        stack.Add("PostgreSQL");
                    if (text.Contains("EntityFrameworkCore"))
                        stack.Add("EF Core");
                }

                if (name is "requirements.txt" or "pyproject.toml")
                {
                    if (text.Contains("fastapi"))
                        stack.Add("FastAPI");
                    if (text.Contains("django"))
                        stack.Add("Django");
                    if (text.Contains("torch"))
                        stack.Add("PyTorch");
                }

                if (name == "go.mod")
                    stack.Add("Go modules");
                if (name == "cargo.toml")
                    stack.Add("Cargo");
            }
        }

        return new(langs, stack.ToArray(), docs, tests, license, lockfile, launch, secrets, paths.Count, total);
    }

    static readonly Dictionary<string, string> Extensions = new()
    {
        {
            ".ts",
            "TypeScript"
        },
        {
            ".tsx",
            "TypeScript"
        },
        {
            ".js",
            "JavaScript"
        },
        {
            ".jsx",
            "JavaScript"
        },
        {
            ".py",
            "Python"
        },
        {
            ".cs",
            "C#"
        },
        {
            ".css",
            "CSS"
        },
        {
            ".scss",
            "CSS"
        },
        {
            ".html",
            "HTML"
        },
        {
            ".go",
            "Go"
        },
        {
            ".rs",
            "Rust"
        },
        {
            ".java",
            "Java"
        },
        {
            ".kt",
            "Kotlin"
        },
        {
            ".swift",
            "Swift"
        },
        {
            ".php",
            "PHP"
        },
        {
            ".vue",
            "Vue"
        },
        {
            ".rb",
            "Ruby"
        },
        {
            ".sql",
            "SQL"
        }
    };
}
