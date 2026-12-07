using StudentManagement.Domain.Entities;

namespace StudentManagement.Application.Services;

public interface ILinkedProfileService
{
    Task EnsureLinkedProfileAsync(User user, string roleName, CancellationToken cancellationToken = default);
    Task<Student> EnsureStudentProfileWithPhoneAsync(User user, string phoneNumber, CancellationToken cancellationToken = default);
    Task<Instructor> EnsureTeacherProfileWithPhoneAsync(User user, string phoneNumber, string? department = null, CancellationToken cancellationToken = default);
}
