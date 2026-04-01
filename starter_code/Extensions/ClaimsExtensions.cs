using System.Security.Claims;
using starter_code.Models.Entities;

namespace starter_code.Extensions;

public static class ClaimsExtensions
{
    public static int GetAuthTokenId(this ClaimsPrincipal user)
    {
        var s = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(s, out var id) ? id : 0;
    }

    public static bool IsAdmin(this ClaimsPrincipal user) =>
        user.IsInRole(Roles.Admin);
}