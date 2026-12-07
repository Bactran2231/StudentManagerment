using Microsoft.AspNetCore.Authorization;
using StudentManagement.Infrastructure.Security;

namespace StudentManagement.Security;

public sealed class ProtectedRouteMiddleware(RequestDelegate next)
{
    private static readonly string[] PublicPrefixes =
    [
        "/auth/login",
        "/auth/register",
        "/auth/forgotpassword",
        "/auth/resetpasswordwithotp",
        "/auth/accessdenied",
        "/auth/logout",
        "/api/auth/login",
        "/api/auth/register",
        "/api/auth/logout",
        "/swagger"
    ];

    public async Task InvokeAsync(HttpContext context)
    {
        var endpoint = context.GetEndpoint();
        var allowAnonymous = endpoint?.Metadata.GetMetadata<IAllowAnonymous>() is not null;

        if (!allowAnonymous && !IsPublicPath(context.Request.Path) && context.User.Identity?.IsAuthenticated != true)
        {
            context.Response.Cookies.Delete(AuthDefaults.JwtCookieName);

            if (context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new
                {
                    message = "Truy cập bị từ chối. Vui lòng đăng nhập để nhận JWT token."
                });
                return;
            }

            var returnUrl = context.Request.Path + context.Request.QueryString;
            var loginUrl = string.IsNullOrEmpty(returnUrl) || returnUrl == "/"
                ? "/Auth/Login"
                : $"/Auth/Login?returnUrl={Uri.EscapeDataString(returnUrl)}";

            context.Response.Redirect(loginUrl);
            return;
        }

        await next(context);
    }

    private static bool IsPublicPath(PathString path)
    {
        var value = path.Value ?? string.Empty;
        return PublicPrefixes.Any(prefix => value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
    }
}

