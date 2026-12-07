using StudentManagement.Application.Models;
using StudentManagement.Application.Repositories;
using StudentManagement.Domain.Constants;
using StudentManagement.Domain.Entities;

namespace StudentManagement.Application.Services;

public sealed class RoleService(IRoleRepository roleRepository) : IRoleService
{
    public Task<IReadOnlyList<Role>> GetAllAsync(CancellationToken cancellationToken = default) =>
        roleRepository.GetAllAsync(cancellationToken);

    public Task<Role?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        roleRepository.GetByIdAsync(id, cancellationToken);

    public async Task<OperationResult> CreateAsync(CreateRoleRequest request, CancellationToken cancellationToken = default)
    {
        var name = request.Name.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            return OperationResult.Fail("Tên vai trò không được để trống.");
        }

        if (await roleRepository.ExistsByNameAsync(name, cancellationToken: cancellationToken))
        {
            return OperationResult.Fail("Vai trò này đã tồn tại.");
        }

        var normalizedPermissions = NormalizePermissions(request.Permissions);

        await roleRepository.AddAsync(new Role
        {
            Name = name,
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            Permissions = normalizedPermissions,
            CreatedAt = DateTime.UtcNow
        }, cancellationToken);

        return OperationResult.Ok();
    }

    public async Task<OperationResult> UpdateAsync(int id, UpdateRoleRequest request, CancellationToken cancellationToken = default)
    {
        var role = await roleRepository.GetByIdAsync(id, cancellationToken);
        if (role is null)
        {
            return OperationResult.Fail("Không tìm thấy vai trò.");
        }

        role.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        role.Permissions = string.Equals(role.Name, SystemRoles.Admin, StringComparison.OrdinalIgnoreCase)
            ? Permissions.AdminDefaults
            : NormalizePermissions(request.Permissions);

        await roleRepository.UpdateAsync(role, cancellationToken);
        return OperationResult.Ok();
    }

    public async Task<OperationResult> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var role = await roleRepository.GetByIdAsync(id, cancellationToken);
        if (role is null)
        {
            return OperationResult.Fail("Không tìm thấy vai trò.");
        }

        if (SystemRoles.ProtectedNames.Contains(role.Name))
        {
            return OperationResult.Fail("Không thể xóa vai trò mặc định của hệ thống.");
        }

        if (role.Users.Count > 0)
        {
            return OperationResult.Fail("Không thể xóa vai trò đang được gán cho tài khoản.");
        }

        await roleRepository.DeleteAsync(role, cancellationToken);
        return OperationResult.Ok();
    }

    private static string NormalizePermissions(IEnumerable<string>? permissions)
    {
        if (permissions is null)
        {
            return string.Empty;
        }

        return string.Join(",", permissions
            .Select(p => p.Trim())
            .Where(Permissions.ValidKeys.Contains)
            .Distinct(StringComparer.OrdinalIgnoreCase));
    }
}
