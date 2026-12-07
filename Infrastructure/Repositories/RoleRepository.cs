using Microsoft.EntityFrameworkCore;
using StudentManagement.Application.Repositories;
using StudentManagement.Domain.Entities;
using StudentManagement.Infrastructure.Persistence;

namespace StudentManagement.Infrastructure.Repositories;

public sealed class RoleRepository(ApplicationDbContext dbContext) : IRoleRepository
{
    public async Task<IReadOnlyList<Role>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Roles
            .AsNoTracking()
            .Include(role => role.Users)
            .OrderBy(role => role.Name)
            .ToListAsync(cancellationToken);

    public Task<Role?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        dbContext.Roles
            .Include(role => role.Users)
            .FirstOrDefaultAsync(role => role.Id == id, cancellationToken);

    public Task<Role?> GetByNameAsync(string name, CancellationToken cancellationToken = default) =>
        dbContext.Roles
            .FirstOrDefaultAsync(role => role.Name.ToLower() == name.ToLower(), cancellationToken);

    public Task<bool> ExistsByNameAsync(string name, int? excludedId = null, CancellationToken cancellationToken = default) =>
        dbContext.Roles.AnyAsync(
            role => role.Name.ToLower() == name.ToLower() && (!excludedId.HasValue || role.Id != excludedId.Value),
            cancellationToken);

    public async Task AddAsync(Role role, CancellationToken cancellationToken = default)
    {
        dbContext.Roles.Add(role);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Role role, CancellationToken cancellationToken = default)
    {
        dbContext.Roles.Update(role);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Role role, CancellationToken cancellationToken = default)
    {
        dbContext.Roles.Remove(role);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
