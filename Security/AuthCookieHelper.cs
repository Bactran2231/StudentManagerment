using StudentManagement.Infrastructure.Security;

namespace StudentManagement.Security;

public static class AuthCookieHelper
{
    public static void SetJwtCookie(HttpResponse response, HttpRequest request, string token, DateTime? expiresAt)
    {
        response.Cookies.Append(AuthDefaults.JwtCookieName, token, new CookieOptions
        {
            HttpOnly = true,
            IsEssential = true,
            SameSite = SameSiteMode.Lax,
            Secure = request.IsHttps,
            Expires = expiresAt.HasValue ? new DateTimeOffset(expiresAt.Value) : DateTimeOffset.UtcNow.AddHours(2)
        });
    }

    public static void ClearJwtCookie(HttpResponse response) =>
        response.Cookies.Delete(AuthDefaults.JwtCookieName);
}

