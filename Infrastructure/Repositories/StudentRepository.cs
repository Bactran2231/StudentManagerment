using Microsoft.EntityFrameworkCore;
using StudentManagement.Application.Repositories;
using StudentManagement.Domain.Entities;
using StudentManagement.Infrastructure.Persistence;

namespace StudentManagement.Infrastructure.Repositories;

public sealed class StudentRepository(ApplicationDbContext dbContext) : IStudentRepository
{
    public async Task<IReadOnlyList<Student>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Students.AsNoTracking().OrderBy(student => student.FullName).ToListAsync(cancellationToken);

    public Task<Student?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        dbContext.Students.AsNoTracking().FirstOrDefaultAsync(student => student.Id == id, cancellationToken);

    public Task<Student?> GetByEmailAsync(string email, CancellationToken cancellationToken = default) =>
        dbContext.Students.AsNoTracking().FirstOrDefaultAsync(student => student.Email.ToLower() == email.ToLower(), cancellationToken);

    public Task<bool> ExistsByStudentCodeAsync(string studentCode, int? excludedId = null, CancellationToken cancellationToken = default) =>
        dbContext.Students.AnyAsync(student => student.StudentCode.ToLower() == studentCode.ToLower() && (!excludedId.HasValue || student.Id != excludedId.Value), cancellationToken);

    public Task<bool> ExistsByEmailAsync(string email, int? excludedId = null, CancellationToken cancellationToken = default) =>
        dbContext.Students.AnyAsync(student => student.Email.ToLower() == email.ToLower() && (!excludedId.HasValue || student.Id != excludedId.Value), cancellationToken);

    public async Task AddAsync(Student student, CancellationToken cancellationToken = default)
    {
        dbContext.Students.Add(student);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Student student, CancellationToken cancellationToken = default)
    {
        dbContext.Students.Update(student);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Student student, CancellationToken cancellationToken = default)
    {
        dbContext.Students.Remove(student);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
