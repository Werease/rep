using System.ComponentModel.DataAnnotations;

namespace Anybyte.Contracts;
public record TextRequest([Required, MinLength(1), MaxLength(4000)] string Text, decimal? Offer);
