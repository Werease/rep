using Anybyte.Contracts;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Anybyte.Servises;

public static class CodeAuditSchema
{
    public static JsonElement ForChunks(CodeChunk[] chunks)
    {
        var schema = JsonNode.Parse(Value.GetRawText())!;
        var ids = new JsonArray();
        foreach (var id in chunks.Select(x => x.Id).Distinct()) ids.Add(id);
        schema["properties"]!["findings"]!["items"]!["properties"]!["chunkId"]!["enum"] = ids;
        return JsonSerializer.SerializeToElement(schema);
    }

    // Provider-constrained output is still validated locally before accepting model text.
    public static bool Matches(JsonElement value) => Matches(value, Value);

    private static bool Matches(JsonElement value, JsonElement schema)
    {
        switch (schema.GetProperty("type").GetString())
        {
            case "object":
                if (value.ValueKind != JsonValueKind.Object) return false;
                var properties = schema.GetProperty("properties");
                foreach (var required in schema.GetProperty("required").EnumerateArray())
                    if (!value.TryGetProperty(required.GetString()!, out _)) return false;
                foreach (var property in value.EnumerateObject())
                    if (!properties.TryGetProperty(property.Name, out var field) || !Matches(property.Value, field)) return false;
                return true;
            case "array":
                return value.ValueKind == JsonValueKind.Array && value.GetArrayLength() <= 15
                    && (!schema.TryGetProperty("maxItems", out var maxItems) || value.GetArrayLength() <= maxItems.GetInt32())
                    && value.EnumerateArray().All(item => Matches(item, schema.GetProperty("items")));
            case "integer": return value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out _);
            case "string":
                return value.ValueKind == JsonValueKind.String && value.GetString()!.Length <= 6000
                    && (!schema.TryGetProperty("maxLength", out var maxLength) || value.GetString()!.Length <= maxLength.GetInt32())
                    && (!schema.TryGetProperty("enum", out var choices) || choices.EnumerateArray().Any(x => x.GetString() == value.GetString()));
            default: return false;
        }
    }

    public static JsonElement Value { get; } = JsonDocument.Parse("""
    {
      "type":"object","additionalProperties":false,
      "properties":{
        "summary":{"type":"string","maxLength":900},
        "findings":{"type":"array","maxItems":5,"items":{
          "type":"object","additionalProperties":false,
          "properties":{
            "chunkId":{"type":"string","maxLength":40},
            "startLine":{"type":"integer"},"endLine":{"type":"integer"},
            "severity":{"type":"string","enum":["critical","high","medium","low","info"]},
            "category":{"type":"string","enum":["security","correctness","architecture","performance","tests","dependencies","maintainability"]},
            "title":{"type":"string","maxLength":160},"evidence":{"type":"string","maxLength":500},
            "explanation":{"type":"string","maxLength":700},"impact":{"type":"string","maxLength":400},
            "recommendation":{"type":"string","maxLength":900},
            "confidence":{"type":"string","enum":["high","medium","low"]},
            "effort":{"type":"string","maxLength":240}
          },
          "required":["chunkId","startLine","endLine","severity","category","title","evidence","explanation","impact","recommendation","confidence","effort"]
        }},
        "recommendations":{"type":"array","maxItems":5,"items":{"type":"string","maxLength":400}},
        "assumptions":{"type":"array","maxItems":5,"items":{"type":"string","maxLength":400}}
      },"required":["summary","findings","recommendations","assumptions"]
    }
    """).RootElement.Clone();
}
