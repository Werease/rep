using System.Net;
using System.Text.Json;

namespace Anybyte.GitHub.Tests;

// This handler has no network access: all fixture responses are deliberately synthetic.
public sealed class FakeAiProvider : HttpMessageHandler, IHttpClientFactory
{
    public string Mode { get; set; } = "valid";
    public List<string> Requests { get; } = new();
    public int FailAfter { get; set; } = int.MaxValue;
    public HttpClient CreateClient(string name) => new(this, false);
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        if (request.RequestUri?.AbsoluteUri != "https://api.tf.selcloud.ru/v1/chat/completions") throw new Exception("Unexpected AI endpoint");
        var body = await request.Content!.ReadAsStringAsync(ct);
        Requests.Add(body);
        if (Requests.Count > FailAfter) return new(HttpStatusCode.ServiceUnavailable) { Content = new StringContent("PRIVATE_PROVIDER_SECRET") };
        if (Mode == "timeout") throw new TaskCanceledException();
        if (Mode == "http-error") return new(HttpStatusCode.Unauthorized) { Content = new StringContent("PRIVATE_PROVIDER_SECRET") };
        if (Mode == "malformed") return Completion("broken-json-PRIVATE_PROVIDER_SECRET");
        if (Mode == "bad-schema") return Completion("{\"summary\":\"PRIVATE_PROVIDER_SECRET\"}");
        if (Mode == "refusal") return Json(new { choices = new[] { new { finish_reason = "stop", message = new { content = (string?)null, refusal = "PRIVATE_PROVIDER_SECRET" } } } });
        if (Mode == "incomplete") return Json(new { choices = new[] { new { finish_reason = "length", message = new { content = "{\"summary\":\"PRIVATE_PROVIDER_SECRET" } } } });
        if (Mode == "tool-call") return Json(new { choices = new[] { new { finish_reason = "stop", message = new { content = "{}", tool_calls = new[] { new { name = "shell", arguments = "PRIVATE_PROVIDER_SECRET" } } } } } });
        using var payload = JsonDocument.Parse(body);
        using var input = JsonDocument.Parse(payload.RootElement.GetProperty("messages")[1].GetProperty("content").GetString()!);
        var chunk = input.RootElement.GetProperty("chunks").EnumerateArray().First();
        var lines = chunk.GetProperty("content").GetString()!.Split('\n').Select(line => line[(line.IndexOf('|') + 1)..]).ToArray();
        var index = Array.FindIndex(lines, x => x.Contains("db.projects.find"));
        if (index < 0) index = 0;
        var start = chunk.GetProperty("startLine").GetInt32() + index;
        var finding = new { chunkId = Mode == "bad-path" ? "nonexistent" : chunk.GetProperty("id").GetString(),
            startLine = Mode == "bad-line" ? 999999 : start, endLine = Mode == "bad-line" ? 999999 : start,
            severity = "high", category = "security", title = "ТЕСТ: проверьте доступ к проекту",
            evidence = Mode == "bad-quote" ? "invented code that was never sent" : lines[index].Trim(),
            explanation = "Синтетический ответ тестового провайдера: проверка владельца не видна в рассмотренном фрагменте.",
            impact = "Гипотеза: чтение чужого проекта, если доступ не ограничен выше по стеку.",
            recommendation = "Проверить серверное ограничение по владельцу и добавить тест доступа другого пользователя.",
            confidence = "medium", effort = "Тестовый пример: 1–3 часа при отсутствии общего фильтра доступа." };
        var text = JsonSerializer.Serialize(new { summary = Mode == "oversized-summary" ? new string('x', 901) : "ТЕСТОВЫЙ ИИ-провайдер. Настоящая модель не вызывалась.",
            findings = Mode == "empty" ? Array.Empty<object>() : new object[] { finding },
            recommendations = new[] { "Проверьте доступ для разных пользователей." }, assumptions = new[] { "Общий фильтр доступа мог остаться вне фрагмента." } });
        return Completion(Mode == "fenced" ? "```json\n" + text + "\n```" : text);
    }
    private HttpResponseMessage Completion(string content)
    {
        if (!Mode.StartsWith("stream", StringComparison.Ordinal))
            return Json(new { choices = new[] { new { finish_reason = "stop", message = new { role = "assistant", content, reasoning_content = "PRIVATE_REASONING_SHOULD_NOT_BE_STORED" } } } });
        var data = new System.Text.StringBuilder(": heartbeat\r\n\r\n");
        void Event(object value) => data.Append("data: ").Append(JsonSerializer.Serialize(value,
            new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping })).Append("\r\n\r\n");
        Event(new { choices = new[] { new { delta = new { reasoning_content = "PRIVATE_REASONING_SHOULD_NOT_BE_STORED · рассуждение" }, finish_reason = (string?)null } } });
        if (Mode == "stream-tool-call") Event(new { choices = new[] { new { delta = new { tool_calls = new[] { new { name = "shell" } } }, finish_reason = (string?)null } } });
        for (var i = 0; i < content.Length; i += 37)
            Event(new { choices = new[] { new { delta = new { content = content.Substring(i, Math.Min(37, content.Length - i)) }, finish_reason = (string?)null } } });
        if (Mode != "stream-broken") Event(new { choices = new[] { new { delta = new { }, finish_reason = Mode == "stream-length" ? "length" : "stop" } } });
        data.Append("data: [DONE]\r\n\r\n");
        var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(new FragmentedStream(System.Text.Encoding.UTF8.GetBytes(data.ToString()))) };
        response.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("text/event-stream");
        return response;
    }
    private sealed class FragmentedStream(byte[] bytes) : MemoryStream(bytes)
    {
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken ct = default) => base.ReadAsync(buffer[..Math.Min(3, buffer.Length)], ct);
        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken ct) => base.ReadAsync(buffer, offset, Math.Min(3, count), ct);
        public override int Read(byte[] buffer, int offset, int count) => base.Read(buffer, offset, Math.Min(3, count));
    }
    private static HttpResponseMessage Json(object value) => new(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(value), System.Text.Encoding.UTF8, "application/json") };
}
