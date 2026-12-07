using System.ComponentModel.DataAnnotations;

namespace StudentManagement.Application.Models;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = "StudentManagement";
    public string Audience { get; set; } = "StudentManagementUsers";
    public int ExpirationMinutes { get; set; } = 120;
}

public sealed class LoginRequest
{
    [Required(ErrorMessage = "Vui lòng nhập email."), EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
    public string Password { get; set; } = string.Empty;
}

public sealed class RegisterRequest
{
    [Required(ErrorMessage = "Vui lòng nhập họ và tên."), StringLength(120)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập email."), EmailAddress(ErrorMessage = "Email không hợp lệ."), StringLength(160)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu."), MinLength(6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự.")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng xác nhận mật khẩu."), Compare(nameof(Password), ErrorMessage = "Mật khẩu xác nhận không khớp.")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Required]
    public string AccountType { get; set; } = "Student";
}

public sealed class UserSummary
{
    public int Id { get; init; }
    public string FullName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string Role { get; init; } = string.Empty;
}

public sealed class AuthResult
{
    public bool Success { get; init; }
    public string? ErrorMessage { get; init; }
    public string? Token { get; init; }
    public DateTime? ExpiresAt { get; init; }
    public UserSummary? User { get; init; }

    public static AuthResult Fail(string message) => new() { Success = false, ErrorMessage = message };

    public static AuthResult Ok(string token, DateTime expiresAt, UserSummary user) =>
        new() { Success = true, Token = token, ExpiresAt = expiresAt, User = user };
}

