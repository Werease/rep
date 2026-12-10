using Anybyte.Configuration;
using Anybyte.Servises;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using System.Text.Json;

namespace Anybyte.GitHub.Tests;

public static class SelectelProbe
{
    public static async Task RunAsync(string repositoryRoot, bool large = false, bool representative = false)
    {
        var config = new ConfigurationBuilder().SetBasePath(Path.Combine(repositoryRoot, "backend/Anybyte.Api"))
            .AddJsonFile("appsettings.json").AddJsonFile("appsettings.Local.json", optional: true).AddEnvironmentVariables().Build();
        var options = config.GetSection("AI").Get<AiAuditOptions>() ?? new();
        if (!options.IsConfigured) { Console.WriteLine("Selectel probe: provider, key or model not configured."); Environment.ExitCode = 1; return; }
        // One bounded live request, using ONLY this artificial example, never project/user files.
        options.MaxRequests = large ? 3 : 1;
        options.MaxOutputTokens = large || representative ? options.OutputLimit : 4096;
        using var output = new MemoryStream();
        using (var zip = new ZipArchive(output, ZipArchiveMode.Create, true))
        {
            if (large || representative)
            {
                for (var i = 0; i < (large ? 24 : 8); i++)
                {
                    using var sample = new StreamWriter(zip.CreateEntry($"example/Controllers/Project{i:00}.cs").Open(), new UTF8Encoding(false));
                    sample.WriteLine($"namespace ArtificialAudit.Sample{i};\npublic sealed class ProjectController{i}\n{{");
                    sample.WriteLine("public string Read(string projectId) => System.IO.File.ReadAllText(\"/srv/projects/\" + projectId + \".json\");");
                    sample.WriteLine("public int Add(int value) { var total = value + 1; return total; }");
                    for (var j = 0; j < 17; j++) sample.WriteLine($"public int Calculate{j}(int value) => checked(value + {j}); // Artificial helper for sample {i}.");
                    sample.WriteLine("}");
                }
            }
            else
            {
                using var writer = new StreamWriter(zip.CreateEntry("example/ProjectController.cs").Open(), new UTF8Encoding(false));
                writer.Write("""
                    public string ReadProject(string projectId)
                    {
                        return System.IO.File.ReadAllText("/srv/projects/" + projectId + ".json");
                    }
                    """);
            }
        }
        var data = output.ToArray();
        var services = new ServiceCollection();
        services.AddHttpClient("ai-audit", client => client.Timeout = Timeout.InfiniteTimeSpan);
        await using var provider = services.BuildServiceProvider();
        var service = new CodeAuditService(provider.GetRequiredService<IHttpClientFactory>(), Options.Create(options));
        Console.WriteLine($"Live Selectel probe: {(large ? "24 artificial code files" : representative ? "8 artificial code files" : "one artificial code example")}, no repository data, at most {options.MaxRequests} requests, output limit {options.MaxOutputTokens} tokens per request, reasoning {options.Effort}. Model: " + options.Model);
        var elapsed = Stopwatch.StartNew();
        var result = await service.AnalyzeAsync(RepositoryCodeReader.Read(data, options), RepositoryInspector.Inspect(data), default);
        Console.WriteLine(JsonSerializer.Serialize(new { result.Status, result.CompletedBatches, FindingCount = result.Findings.Length,
            result.TotalBatches, result.ReviewedFiles, result.ReviewedCharacters, result.RejectedFindings, result.ReasoningCharacters, ElapsedSeconds = Math.Round(elapsed.Elapsed.TotalSeconds, 1), result.Errors }));
        if (result.CompletedBatches == 0) Environment.ExitCode = 1;
    }
}
