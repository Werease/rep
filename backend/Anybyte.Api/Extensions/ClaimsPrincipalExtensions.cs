using System.Security.Claims;

namespace Anybyte.Extensions;
public static class ClaimsPrincipalExtensions
{
    public static Guid Id(this ClaimsPrincipal user) => Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : Guid.Empty;
}
