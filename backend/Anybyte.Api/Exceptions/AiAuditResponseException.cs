namespace Anybyte.Exceptions;

// Messages are generated locally; never populate this exception with provider content.
public sealed class AiAuditResponseException(string message) : Exception(message);
