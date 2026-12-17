using System.Security.Claims;
using VeterinerKlinik.Web.Data;

namespace VeterinerKlinik.Web.Security;

public static class UserClaimsExtensions
{
    public static string GetUserId(this ClaimsPrincipal user)
        => user.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    public static bool IsAdmin(this ClaimsPrincipal user)
        => user.IsInRole(SeedData.RoleAdmin);

    public static bool IsVeteriner(this ClaimsPrincipal user)
        => user.IsInRole(SeedData.RoleVeteriner);
}
