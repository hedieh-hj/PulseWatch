using System.Security.Claims;

namespace PulseWatch.Api;
public static class UserClaims
{
    public static bool TryGetUserId(this ClaimsPrincipal user, out Guid id) => Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out id);
}
