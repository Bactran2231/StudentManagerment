using Microsoft.EntityFrameworkCore;
using StudentManagement.Application.Repositories;
using StudentManagement.Domain.Entities;
using StudentManagement.Infrastructure.Persistence;

namespace StudentManagement.Infrastructure.Repositories;

public sealed class CourseRepository(ApplicationDbContext dbContext) : ICourseRepository
{
    public async Task<IReadOnlyList<Course>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Courses.AsNoTracking().Include(course => course.Instructor)
            .OrderBy(course => course.CourseCode).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Course>> GetByInstructorEmailAsync(string email, CancellationToken cancellationToken = default) =>
        await dbContext.Courses.AsNoTracking()
            .Include(course => course.Instructor)
            .Where(course => course.Instructor != null && course.Instructor.Email.ToLower() == email.ToLower())
            .OrderBy(course => course.CourseCode)
            .ToListAsync(cancellationToken);

    public Task<Course?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        dbContext.Courses.AsNoTracking().Include(course => course.Instructor)
            .FirstOrDefaultAsync(course => course.Id == id, cancellationToken);

    public Task<bool> ExistsByCourseCodeAsync(string courseCode, int? excludedId = null, CancellationToken cancellationToken = default) =>
        dbContext.Courses.AnyAsync(course => course.CourseCode.ToLower() == courseCode.ToLower() && (!excludedId.HasValue || course.Id != excludedId.Value), cancellationToken);

    public async Task AddAsync(Course course, CancellationToken cancellationToken = default)
    {
        dbContext.Courses.Add(course);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Course course, CancellationToken cancellationToken = default)
    {
        dbContext.Courses.Update(course);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Course course, CancellationToken cancellationToken = default)
    {
        dbContext.Courses.Remove(course);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
