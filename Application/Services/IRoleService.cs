using StudentManagement.Application.Models;
using StudentManagement.Domain.Entities;

namespace StudentManagement.Application.Services;

public interface IRoleService
{
    Task<IReadOnlyList<Role>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Role?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<OperationResult> CreateAsync(CreateRoleRequest request, CancellationToken cancellationToken = default);
    Task<OperationResult> UpdateAsync(int id, UpdateRoleRequest request, CancellationToken cancellationToken = default);
    Task<OperationResult> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
