using System.Security.Claims;
using StudentManagement.Domain.Constants;

namespace StudentManagement.Security;

public static class ClaimsPrincipalExtensions
{
    public static bool HasPermission(this ClaimsPrincipal user, string permission)
    {
        if (user.Identity?.IsAuthenticated != true)
        {
            return false;
        }

        if (user.IsInRole(SystemRoles.Admin))
        {
            return true;
        }

        return user.HasClaim(claim =>
            claim.Type == "permission" &&
            string.Equals(claim.Value, permission, StringComparison.OrdinalIgnoreCase));
    }

    public static int GetUserId(this ClaimsPrincipal user) =>
        int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
}
