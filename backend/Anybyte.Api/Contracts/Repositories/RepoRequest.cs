using System.ComponentModel.DataAnnotations;

namespace Anybyte.Contracts;
public record RepoRequest(string Repository, bool Private);
