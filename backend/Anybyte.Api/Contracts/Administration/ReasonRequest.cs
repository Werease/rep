using System.ComponentModel.DataAnnotations;

namespace Anybyte.Contracts;
public record ReasonRequest([Required, MinLength(3), MaxLength(2000)] string Reason);
