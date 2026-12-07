using StudentManagement.Application.Repositories;
using StudentManagement.Domain.Entities;

namespace StudentManagement.Application.Services;

public sealed class CourseService(ICourseRepository repository) : ICourseService
{
    public Task<IReadOnlyList<Course>> GetAllAsync(CancellationToken cancellationToken = default) =>
        repository.GetAllAsync(cancellationToken);

    public Task<IReadOnlyList<Course>> GetByInstructorEmailAsync(string email, CancellationToken cancellationToken = default) =>
        repository.GetByInstructorEmailAsync(email, cancellationToken);

    public Task<Course?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        repository.GetByIdAsync(id, cancellationToken);

    public async Task<bool> IsCourseCodeAvailableAsync(string courseCode, int? excludedId = null, CancellationToken cancellationToken = default) =>
        !await repository.ExistsByCourseCodeAsync(courseCode.Trim(), excludedId, cancellationToken);

    public Task CreateAsync(Course course, CancellationToken cancellationToken = default)
    {
        course.CourseCode = course.CourseCode.Trim();
        course.Name = course.Name.Trim();
        return repository.AddAsync(course, cancellationToken);
    }

    public async Task<bool> UpdateAsync(int id, Course course, CancellationToken cancellationToken = default)
    {
        var existing = await repository.GetByIdAsync(id, cancellationToken);
        if (existing is null)
        {
            return false;
        }

        existing.CourseCode = course.CourseCode.Trim();
        existing.Name = course.Name.Trim();
        existing.Credits = course.Credits;
        existing.InstructorId = course.InstructorId;
        existing.Instructor = null;
        await repository.UpdateAsync(existing, cancellationToken);
        return true;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var course = await repository.GetByIdAsync(id, cancellationToken);
        if (course is null)
        {
            return false;
        }

        await repository.DeleteAsync(course, cancellationToken);
        return true;
    }
}
