using StudentManagement.Application.Models;
using StudentManagement.Domain.Entities;

namespace StudentManagement.Application.Services;

public interface IEnrollmentService
{
    Task<IReadOnlyList<Enrollment>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Enrollment>> GetForStudentEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Enrollment>> GetForInstructorEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Enrollment>> GetByStudentIdAsync(int studentId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Enrollment>> GetByCourseIdAsync(int courseId, CancellationToken cancellationToken = default);
    Task<Enrollment?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<OperationResult> EnrollAsync(CreateEnrollmentRequest request, CancellationToken cancellationToken = default);
    Task<OperationResult> UpdateAsync(int id, UpdateEnrollmentRequest request, string? instructorEmailScope = null, CancellationToken cancellationToken = default);
    Task<OperationResult> UnenrollAsync(int id, CancellationToken cancellationToken = default);
}
