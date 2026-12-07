using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentManagement.Application.Models;
using StudentManagement.Application.Services;
using StudentManagement.Security;

namespace StudentManagement.Controllers.Api;

[ApiController]
[Route("api/auth")]
public sealed class AuthApiController(IAuthService authService, IUserService userService) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var result = await authService.LoginAsync(request, cancellationToken);
        if (!result.Success || string.IsNullOrWhiteSpace(result.Token))
        {
            return Unauthorized(new { message = result.ErrorMessage ?? "Email hoặc mật khẩu không chính xác." });
        }

        AuthCookieHelper.SetJwtCookie(Response, Request, result.Token, result.ExpiresAt);
        return Ok(new
        {
            token = result.Token,
            tokenType = "Bearer",
            expiresAt = result.ExpiresAt,
            user = result.User
        });
    }

    [AllowAnonymous]
    [HttpPost("register")]
    public IActionResult Register() =>
        StatusCode(StatusCodes.Status403Forbidden, new
        {
            message = "Chức năng tự đăng ký đã tắt. Tài khoản Sinh viên và Giảng viên do Admin cấp tự động."
        });

    [AllowAnonymous]
    [HttpPost("logout")]
    public IActionResult Logout()
    {
        AuthCookieHelper.ClearJwtCookie(Response);
        return Ok(new { message = "Đã đăng xuất." });
    }

    [ProtectedRoute]
    [HttpGet("me")]
    public IActionResult Me() =>
        Ok(new
        {
            id = User.GetUserId(),
            fullName = User.FindFirstValue(ClaimTypes.Name),
            email = User.FindFirstValue(ClaimTypes.Email),
            role = User.FindFirstValue(ClaimTypes.Role),
            permissions = User.FindAll("permission").Select(c => c.Value).Distinct().ToList()
        });

    [ProtectedRoute]
    [HttpPut("profile")]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var result = await userService.UpdateProfileAsync(User.GetUserId(), request, cancellationToken);
        return result.Succeeded
            ? Ok(new { message = "Đã cập nhật hồ sơ cá nhân." })
            : BadRequest(new { message = result.ErrorMessage });
    }

    [ProtectedRoute]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var result = await userService.ChangePasswordAsync(User.GetUserId(), request, cancellationToken);
        return result.Succeeded
            ? Ok(new { message = "Đã đổi mật khẩu thành công." })
            : BadRequest(new { message = result.ErrorMessage });
    }
}
