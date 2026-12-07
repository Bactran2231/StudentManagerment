using StudentManagement.Application.Models;
using StudentManagement.Domain.Entities;

namespace StudentManagement.Application.Services;

public interface IUserService
{
    Task<IReadOnlyList<User>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<OperationResult> CreateAsync(AdminCreateUserRequest request, CancellationToken cancellationToken = default);
    Task<ProvisionStudentAccountResult> ProvisionStudentAsync(ProvisionStudentAccountRequest request, CancellationToken cancellationToken = default);
    Task<OperationResult> UpdateRoleAndStatusAsync(int id, int currentUserId, UpdateUserRoleRequest request, CancellationToken cancellationToken = default);
    Task<OperationResult> UpdateDetailsAsync(int id, int currentUserId, UpdateUserRequest request, CancellationToken cancellationToken = default);
    Task<OperationResult> ResetPasswordAsync(int id, ResetPasswordRequest request, CancellationToken cancellationToken = default);
    Task<OperationResult> UpdateProfileAsync(int userId, UpdateProfileRequest request, CancellationToken cancellationToken = default);
    Task<OperationResult> ChangePasswordAsync(int userId, ChangePasswordRequest request, CancellationToken cancellationToken = default);
    Task<OperationResult> DeleteAsync(int id, int currentUserId, CancellationToken cancellationToken = default);
}
