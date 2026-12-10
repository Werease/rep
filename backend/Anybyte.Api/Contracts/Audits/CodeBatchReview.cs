using System.Text.Json;

namespace Anybyte.Contracts;

public sealed record CodeBatchReview(JsonElement Report, int ReasoningCharacters);
