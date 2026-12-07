using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using StudentManagement.Domain.Constants;

namespace StudentManagement.Security;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class ProtectedRouteAttribute : Attribute, IAuthorizationFilter
{
    public string? Roles { get; set; }
    public string? Permission { get; set; }

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var allowAnonymous = context.ActionDescriptor.EndpointMetadata
            .OfType<IAllowAnonymous>()
            .Any();
        if (allowAnonymous)
        {
            return;
        }

        var user = context.HttpContext.User;
        if (user.Identity?.IsAuthenticated != true)
        {
            context.Result = new ChallengeResult();
            return;
        }

        if (user.IsInRole(SystemRoles.Admin))
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(Permission))
        {
            if (user.HasPermission(Permission))
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(Roles))
            {
                context.Result = new ForbidResult();
                return;
            }
        }

        if (string.IsNullOrWhiteSpace(Roles))
        {
            return;
        }

        var allowedRoles = Roles
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (!allowedRoles.Any(user.IsInRole))
        {
            context.Result = new ForbidResult();
        }
    }
}
