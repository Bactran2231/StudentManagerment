using Microsoft.EntityFrameworkCore;
using StudentManagement.Application.Repositories;
using StudentManagement.Domain.Entities;
using StudentManagement.Infrastructure.Persistence;

namespace StudentManagement.Infrastructure.Repositories;

public sealed class EnrollmentRepository(ApplicationDbContext dbContext) : IEnrollmentRepository
{
    public async Task<IReadOnlyList<Enrollment>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Enrollments
            .AsNoTracking()
            .Include(enrollment => enrollment.Student)
            .Include(enrollment => enrollment.Course)
            .ThenInclude(course => course!.Instructor)
            .OrderByDescending(enrollment => enrollment.EnrolledAt)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Enrollment>> GetByStudentEmailAsync(string email, CancellationToken cancellationToken = default) =>
        await dbContext.Enrollments
            .AsNoTracking()
            .Include(enrollment => enrollment.Student)
            .Include(enrollment => enrollment.Course)
            .ThenInclude(course => course!.Instructor)
            .Where(enrollment => enrollment.Student != null && enrollment.Student.Email.ToLower() == email.ToLower())
            .OrderByDescending(enrollment => enrollment.EnrolledAt)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Enrollment>> GetByInstructorEmailAsync(string email, CancellationToken cancellationToken = default) =>
        await dbContext.Enrollments
            .AsNoTracking()
            .Include(enrollment => enrollment.Student)
            .Include(enrollment => enrollment.Course)
            .ThenInclude(course => course!.Instructor)
            .Where(enrollment => enrollment.Course != null &&
                                 enrollment.Course.Instructor != null &&
                                 enrollment.Course.Instructor.Email.ToLower() == email.ToLower())
            .OrderByDescending(enrollment => enrollment.EnrolledAt)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Enrollment>> GetByStudentIdAsync(int studentId, CancellationToken cancellationToken = default) =>
        await dbContext.Enrollments
            .AsNoTracking()
            .Include(enrollment => enrollment.Student)
            .Include(enrollment => enrollment.Course)
            .ThenInclude(course => course!.Instructor)
            .Where(enrollment => enrollment.StudentId == studentId)
            .OrderByDescending(enrollment => enrollment.EnrolledAt)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Enrollment>> GetByCourseIdAsync(int courseId, CancellationToken cancellationToken = default) =>
        await dbContext.Enrollments
            .AsNoTracking()
            .Include(enrollment => enrollment.Student)
            .Include(enrollment => enrollment.Course)
            .ThenInclude(course => course!.Instructor)
            .Where(enrollment => enrollment.CourseId == courseId)
            .OrderBy(enrollment => enrollment.Student!.FullName)
            .ToListAsync(cancellationToken);

    public Task<Enrollment?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        dbContext.Enrollments
            .Include(enrollment => enrollment.Student)
            .Include(enrollment => enrollment.Course)
            .ThenInclude(course => course!.Instructor)
            .FirstOrDefaultAsync(enrollment => enrollment.Id == id, cancellationToken);

    public Task<bool> ExistsAsync(int studentId, int courseId, CancellationToken cancellationToken = default) =>
        dbContext.Enrollments.AnyAsync(
            enrollment => enrollment.StudentId == studentId && enrollment.CourseId == courseId,
            cancellationToken);

    public async Task AddAsync(Enrollment enrollment, CancellationToken cancellationToken = default)
    {
        dbContext.Enrollments.Add(enrollment);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Enrollment enrollment, CancellationToken cancellationToken = default)
    {
        dbContext.Enrollments.Update(enrollment);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Enrollment enrollment, CancellationToken cancellationToken = default)
    {
        dbContext.Enrollments.Remove(enrollment);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
