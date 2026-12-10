using Anybyte.Contracts;
using Anybyte.Exceptions;
using System.Text;
using System.Text.Json;

namespace Anybyte.Servises;

public static class SelectelResponseReader
{
    public static async Task<SelectelCompletion> ReadAsync(HttpResponseMessage response, CancellationToken ct, int maxOutputTokens = 7000)
    {
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        if (!string.Equals(response.Content.Headers.ContentType?.MediaType, "text/event-stream", StringComparison.OrdinalIgnoreCase))
        {
            var bytes = await RepositoryInspector.ReadLimited(stream, 512000, ct);
            using var doc = JsonDocument.Parse(bytes);
            var choice = Choice(doc.RootElement);
            Finish(choice.GetProperty("finish_reason").GetString());
            var message = choice.GetProperty("message");
            RejectToolsOrRefusal(message);
            return new(message.GetProperty("content").GetString() ?? throw new JsonException(),
                message.TryGetProperty("reasoning_content", out var reasoning) && reasoning.ValueKind == JsonValueKind.String ? reasoning.GetString()!.Length : 0);
        }
        using var limited = new LimitedReadStream(stream, Math.Clamp(maxOutputTokens * 512L, 4 * 1024 * 1024, 24 * 1024 * 1024));
        using var reader = new StreamReader(limited, Encoding.UTF8);
        var text = new StringBuilder();
        var frame = new StringBuilder();
        var finished = false;
        var done = false;
        var reasoningCharacters = 0;
        void ConsumeFrame()
        {
            if (frame.Length == 0) return;
            var data = frame.ToString().Trim();
            frame.Clear();
            if (data == "[DONE]") { done = true; return; }
            using var doc = JsonDocument.Parse(data);
            var choices = doc.RootElement.GetProperty("choices");
            if (choices.ValueKind != JsonValueKind.Array) throw new JsonException();
            if (choices.GetArrayLength() == 0) return; // Usage-only event.
            var choice = Choice(doc.RootElement);
            if (choice.TryGetProperty("delta", out var delta))
            {
                RejectToolsOrRefusal(delta);
                // Count only; never accumulate, persist or expose reasoning text.
                if (delta.TryGetProperty("reasoning_content", out var reasoning) && reasoning.ValueKind == JsonValueKind.String)
                    reasoningCharacters += reasoning.GetString()!.Length;
                if (delta.TryGetProperty("content", out var part) && part.ValueKind != JsonValueKind.Null)
                {
                    if (finished) throw new JsonException();
                    text.Append(part.GetString());
                    if (text.Length > 128000) throw new ApiException(502, "Response size exceeded");
                }
            }
            if (choice.TryGetProperty("finish_reason", out var finish) && finish.ValueKind != JsonValueKind.Null)
            { Finish(finish.GetString()); finished = true; }
        }
        while (await reader.ReadLineAsync(ct) is { } line)
        {
            if (line.Length > 64000) throw new ApiException(502, "Response size exceeded");
            if (line.Length == 0)
            { ConsumeFrame(); if (done) break; }
            else if (line.StartsWith("data:", StringComparison.Ordinal))
            {
                frame.Append(line.AsSpan(5).TrimStart()); frame.Append('\n');
                if (frame.Length > 128000) throw new ApiException(502, "Response size exceeded");
            }
        }
        ConsumeFrame();
        if (!finished || text.Length == 0) throw new AiAuditResponseException("Поток Selectel оборвался до готового ответа. Пакет не проанализирован.");
        return new(text.ToString(), reasoningCharacters);
    }
    private static JsonElement Choice(JsonElement root)
    {
        var choices = root.GetProperty("choices");
        if (choices.ValueKind != JsonValueKind.Array || choices.GetArrayLength() != 1) throw new JsonException();
        return choices[0];
    }
    private static void Finish(string? reason)
    {
        if (reason == "length") throw new AiAuditResponseException("Модель исчерпала лимит выходных токенов до готового отчёта. Уменьшите MaxBatchCharacters или увеличьте MaxOutputTokens на сервере.");
        if (reason != "stop") throw new JsonException();
    }
    private static void RejectToolsOrRefusal(JsonElement message)
    {
        if (message.TryGetProperty("refusal", out var refusal) && refusal.ValueKind != JsonValueKind.Null) throw new JsonException();
        if (message.TryGetProperty("tool_calls", out var calls) && calls.ValueKind != JsonValueKind.Null
            && (calls.ValueKind != JsonValueKind.Array || calls.GetArrayLength() > 0)) throw new JsonException();
    }
}
