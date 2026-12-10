using System.Text.Json;

namespace Anybyte.Serialization;
public static class DataJson
{
    public static string Encode<T>(T value) => JsonSerializer.Serialize(value);
    public static T Decode<T>(string? json, T fallback)
    {
        try
        {
            return JsonSerializer.Deserialize<T>(json ?? "") ?? fallback;
        }
        catch
        {
            return fallback;
        }
    }
}
