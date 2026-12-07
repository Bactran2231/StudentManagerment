using StudentManagement.Application.Models;
using StudentManagement.Application.Repositories;
using StudentManagement.Domain.Constants;
using StudentManagement.Domain.Entities;

namespace StudentManagement.Application.Services;

public sealed class UserService(
    IUserRepository userRepository,
    IRoleRepository roleRepository,
    ILinkedProfileService linkedProfileService,
    IPasswordService passwordService) : IUserService
{
    public Task<IReadOnlyList<User>> GetAllAsync(CancellationToken cancellationToken = default) =>
        userRepository.GetAllAsync(cancellationToken);

    public Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        userRepository.GetByIdAsync(id, cancellationToken);

    public async Task<OperationResult> CreateAsync(AdminCreateUserRequest request, CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (await userRepository.ExistsByEmailAsync(email, cancellationToken: cancellationToken))
        {
            return OperationResult.Fail("Email đã được sử dụng.");
        }

        var role = await roleRepository.GetByIdAsync(request.RoleId, cancellationToken);
        if (role is null)
        {
            return OperationResult.Fail("Vai trò không tồn tại.");
        }

        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = email,
            RoleId = role.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        user.PasswordHash = passwordService.HashPassword(user, request.Password);

        await userRepository.AddAsync(user, cancellationToken);
        await linkedProfileService.EnsureLinkedProfileAsync(user, role.Name, cancellationToken);
        return OperationResult.Ok();
    }

    public async Task<ProvisionStudentAccountResult> ProvisionStudentAsync(ProvisionStudentAccountRequest request, CancellationToken cancellationToken = default)
    {
        var email = request.Email?.Trim().ToLowerInvariant() ?? string.Empty;
        var phone = request.PhoneNumber?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
        {
            return ProvisionStudentAccountResult.Fail("Vui lòng nhập địa chỉ Gmail hợp lệ.");
        }

        if (string.IsNullOrWhiteSpace(phone))
        {
            return ProvisionStudentAccountResult.Fail("Vui lòng nhập số điện thoại.");
        }

        if (await userRepository.ExistsByEmailAsync(email, cancellationToken: cancellationToken))
        {
            return ProvisionStudentAccountResult.Fail("Gmail này đã tồn tại tài khoản trong hệ thống.");
        }

        var isTeacher = string.Equals(request.AccountType?.Trim(), SystemRoles.Teacher, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(request.AccountType?.Trim(), "Instructor", StringComparison.OrdinalIgnoreCase);
        var targetRoleName = isTeacher ? SystemRoles.Teacher : SystemRoles.Student;

        var targetRole = await roleRepository.GetByNameAsync(targetRoleName, cancellationToken);
        if (targetRole is null)
        {
            return ProvisionStudentAccountResult.Fail($"Không tìm thấy vai trò {targetRoleName} trong hệ thống.");
        }

        var fullName = !string.IsNullOrWhiteSpace(request.FullName)
            ? request.FullName.Trim()
            : DeriveNameFromEmail(email);

        var generatedPassword = GenerateRandomPassword();

        var user = new User
        {
            FullName = fullName,
            Email = email,
            RoleId = targetRole.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        user.PasswordHash = passwordService.HashPassword(user, generatedPassword);

        await userRepository.AddAsync(user, cancellationToken);

        if (isTeacher)
        {
            await linkedProfileService.EnsureTeacherProfileWithPhoneAsync(user, phone, request.Department, cancellationToken);
            return ProvisionStudentAccountResult.Ok(null, user.FullName, user.Email, phone, generatedPassword, SystemRoles.Teacher);
        }

        var student = await linkedProfileService.EnsureStudentProfileWithPhoneAsync(user, phone, cancellationToken);
        return ProvisionStudentAccountResult.Ok(student.StudentCode, user.FullName, user.Email, phone, generatedPassword, SystemRoles.Student);
    }

    private static string DeriveNameFromEmail(string email)
    {
        var local = email.Split('@')[0];
        var parts = local
            .Split(['.', '_', '-'], StringSplitOptions.RemoveEmptyEntries)
            .Select(p => char.ToUpperInvariant(p[0]) + (p.Length > 1 ? p[1..] : string.Empty));
        var derived = string.Join(" ", parts);
        return string.IsNullOrWhiteSpace(derived) ? "Sinh viên mới" : derived;
    }

    private static string GenerateRandomPassword()
    {
        const string letters = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz";
        var digits = System.Security.Cryptography.RandomNumberGenerator.GetInt32(1000, 9999);
        var c1 = letters[System.Security.Cryptography.RandomNumberGenerator.GetInt32(letters.Length)];
        var c2 = letters[System.Security.Cryptography.RandomNumberGenerator.GetInt32(letters.Length)];
        return $"Edu@{digits}{c1}{c2}";
    }

    public async Task<OperationResult> UpdateRoleAndStatusAsync(int id, int currentUserId, UpdateUserRoleRequest request, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByIdAsync(id, cancellationToken);
        if (user is null)
        {
            return OperationResult.Fail("Không tìm thấy tài khoản.");
        }

        var targetRole = await roleRepository.GetByIdAsync(request.RoleId, cancellationToken);
        if (targetRole is null)
        {
            return OperationResult.Fail("Vai trò không tồn tại.");
        }

        var guardError = await ValidateAdminGuardsAsync(user, id, currentUserId, targetRole.Name, request.IsActive, cancellationToken);
        if (guardError is not null)
        {
            return OperationResult.Fail(guardError);
        }

        user.RoleId = targetRole.Id;
        user.IsActive = request.IsActive;
        await userRepository.UpdateAsync(user, cancellationToken);
        await linkedProfileService.EnsureLinkedProfileAsync(user, targetRole.Name, cancellationToken);
        return OperationResult.Ok();
    }

    public async Task<OperationResult> UpdateDetailsAsync(int id, int currentUserId, UpdateUserRequest request, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByIdAsync(id, cancellationToken);
        if (user is null)
        {
            return OperationResult.Fail("Không tìm thấy tài khoản.");
        }

        var email = request.Email.Trim().ToLowerInvariant();
        if (await userRepository.ExistsByEmailAsync(email, id, cancellationToken))
        {
            return OperationResult.Fail("Email đã được sử dụng bởi tài khoản khác.");
        }

        var targetRole = await roleRepository.GetByIdAsync(request.RoleId, cancellationToken);
        if (targetRole is null)
        {
            return OperationResult.Fail("Vai trò không tồn tại.");
        }

        var guardError = await ValidateAdminGuardsAsync(user, id, currentUserId, targetRole.Name, request.IsActive, cancellationToken);
        if (guardError is not null)
        {
            return OperationResult.Fail(guardError);
        }

        user.FullName = request.FullName.Trim();
        user.Email = email;
        user.RoleId = targetRole.Id;
        user.IsActive = request.IsActive;
        await userRepository.UpdateAsync(user, cancellationToken);
        await linkedProfileService.EnsureLinkedProfileAsync(user, targetRole.Name, cancellationToken);
        return OperationResult.Ok();
    }

    public async Task<OperationResult> ResetPasswordAsync(int id, ResetPasswordRequest request, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByIdAsync(id, cancellationToken);
        if (user is null)
        {
            return OperationResult.Fail("Không tìm thấy tài khoản.");
        }

        user.PasswordHash = passwordService.HashPassword(user, request.NewPassword);
        await userRepository.UpdateAsync(user, cancellationToken);
        return OperationResult.Ok();
    }

    public async Task<OperationResult> UpdateProfileAsync(int userId, UpdateProfileRequest request, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            return OperationResult.Fail("Không tìm thấy tài khoản.");
        }

        user.FullName = request.FullName.Trim();
        await userRepository.UpdateAsync(user, cancellationToken);
        return OperationResult.Ok();
    }

    public async Task<OperationResult> ChangePasswordAsync(int userId, ChangePasswordRequest request, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            return OperationResult.Fail("Không tìm thấy tài khoản.");
        }

        if (!passwordService.VerifyPassword(user, request.CurrentPassword))
        {
            return OperationResult.Fail("Mật khẩu hiện tại không chính xác.");
        }

        if (request.CurrentPassword == request.NewPassword)
        {
            return OperationResult.Fail("Mật khẩu mới phải khác mật khẩu hiện tại.");
        }

        user.PasswordHash = passwordService.HashPassword(user, request.NewPassword);
        await userRepository.UpdateAsync(user, cancellationToken);
        return OperationResult.Ok();
    }

    public async Task<OperationResult> DeleteAsync(int id, int currentUserId, CancellationToken cancellationToken = default)
    {
        if (id == currentUserId)
        {
            return OperationResult.Fail("Không thể xóa tài khoản đang đăng nhập.");
        }

        var user = await userRepository.GetByIdAsync(id, cancellationToken);
        if (user is null)
        {
            return OperationResult.Fail("Không tìm thấy tài khoản.");
        }

        if (user.IsActive && string.Equals(user.Role?.Name, SystemRoles.Admin, StringComparison.OrdinalIgnoreCase) &&
            await userRepository.CountActiveByRoleNameAsync(SystemRoles.Admin, cancellationToken) <= 1)
        {
            return OperationResult.Fail("Không thể xóa tài khoản Admin cuối cùng.");
        }

        await userRepository.DeleteAsync(user, cancellationToken);
        return OperationResult.Ok();
    }

    private async Task<string?> ValidateAdminGuardsAsync(
        User user,
        int id,
        int currentUserId,
        string targetRoleName,
        bool targetIsActive,
        CancellationToken cancellationToken)
    {
        if (id == currentUserId && !targetIsActive)
        {
            return "Không thể tự khóa tài khoản đang đăng nhập.";
        }

        var wasActiveAdmin = user.IsActive && string.Equals(user.Role?.Name, SystemRoles.Admin, StringComparison.OrdinalIgnoreCase);
        var staysActiveAdmin = targetIsActive && string.Equals(targetRoleName, SystemRoles.Admin, StringComparison.OrdinalIgnoreCase);
        if (wasActiveAdmin && !staysActiveAdmin &&
            await userRepository.CountActiveByRoleNameAsync(SystemRoles.Admin, cancellationToken) <= 1)
        {
            return "Phải giữ lại ít nhất một tài khoản Admin đang hoạt động.";
        }

        return null;
    }
}
