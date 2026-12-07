using StudentManagement.Domain.Entities;

namespace StudentManagement.Application.Repositories;

public interface IEnrollmentRepository
{
    Task<IReadOnlyList<Enrollment>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Enrollment>> GetByStudentEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Enrollment>> GetByInstructorEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Enrollment>> GetByStudentIdAsync(int studentId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Enrollment>> GetByCourseIdAsync(int courseId, CancellationToken cancellationToken = default);
    Task<Enrollment?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(int studentId, int courseId, CancellationToken cancellationToken = default);
    Task AddAsync(Enrollment enrollment, CancellationToken cancellationToken = default);
    Task UpdateAsync(Enrollment enrollment, CancellationToken cancellationToken = default);
    Task DeleteAsync(Enrollment enrollment, CancellationToken cancellationToken = default);
}
