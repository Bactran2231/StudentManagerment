using StudentManagement.Application.Models;
using StudentManagement.Application.Repositories;
using StudentManagement.Domain.Constants;
using StudentManagement.Domain.Entities;

namespace StudentManagement.Application.Services;

public sealed class AuthService(
    IUserRepository userRepository,
    IRoleRepository roleRepository,
    ILinkedProfileService linkedProfileService,
    IPasswordService passwordService,
    IJwtTokenGenerator jwtTokenGenerator) : IAuthService
{
    public async Task<AuthResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await userRepository.GetByEmailAsync(email, cancellationToken);
        if (user is null || !passwordService.VerifyPassword(user, request.Password))
        {
            return AuthResult.Fail("Email hoặc mật khẩu không chính xác.");
        }

        if (!user.IsActive)
        {
            return AuthResult.Fail("Tài khoản đã bị vô hiệu hóa.");
        }

        var roleName = user.Role?.Name ?? SystemRoles.Student;
        var (token, expiresAt) = jwtTokenGenerator.GenerateToken(user, roleName);

        return AuthResult.Ok(token, expiresAt, new UserSummary
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = roleName
        });
    }

    public async Task<AuthResult> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (await userRepository.ExistsByEmailAsync(email, cancellationToken: cancellationToken))
        {
            return AuthResult.Fail("Email này đã được đăng ký.");
        }

        var requestedRole = request.AccountType.Trim();
        var roleName = requestedRole.Equals(SystemRoles.Teacher, StringComparison.OrdinalIgnoreCase)
            || requestedRole.Equals("Instructor", StringComparison.OrdinalIgnoreCase)
            ? SystemRoles.Teacher
            : requestedRole.Equals(SystemRoles.Student, StringComparison.OrdinalIgnoreCase)
                ? SystemRoles.Student
                : string.Empty;

        if (string.IsNullOrEmpty(roleName))
        {
            return AuthResult.Fail("Đăng ký công khai chỉ hỗ trợ loại tài khoản Student hoặc Teacher.");
        }

        var role = await roleRepository.GetByNameAsync(roleName, cancellationToken);
        if (role is null)
        {
            return AuthResult.Fail("Không tìm thấy vai trò tương ứng trong hệ thống.");
        }

        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = email,
            RoleId = role.Id,
            Role = role,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        user.PasswordHash = passwordService.HashPassword(user, request.Password);

        await userRepository.AddAsync(user, cancellationToken);
        await linkedProfileService.EnsureLinkedProfileAsync(user, role.Name, cancellationToken);

        var (token, expiresAt) = jwtTokenGenerator.GenerateToken(user, role.Name);
        return AuthResult.Ok(token, expiresAt, new UserSummary
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = role.Name
        });
    }
}
