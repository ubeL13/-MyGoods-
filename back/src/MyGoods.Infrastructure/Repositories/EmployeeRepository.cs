using Microsoft.EntityFrameworkCore;
using MyGoods.Core.Entities;
using MyGoods.Core.Enums;
using MyGoods.Core.Repositories;
using MyGoods.Infrastructure.Data;

namespace MyGoods.Infrastructure.Repositories;

/// <summary>
/// Репозиторий сотрудников.
/// </summary>
/// <param name="dbContext">Контекст базы данных</param>
public class EmployeeRepository(AppDbContext dbContext) : Repository<Employee>(dbContext), IEmployeeRepository
{
    /// <inheritdoc />
    public async Task<Employee?> GetByLogin(string login)
    {
        // Логины хранятся в нижнем регистре — приводим и введённый
        var normalized = login.Trim().ToLowerInvariant();
        return await Set.FirstOrDefaultAsync(e => e.Login == normalized);
    }

    /// <inheritdoc />
    public async Task<(List<Employee> Items, int Total)> Search(
        string? search, EmployeeRole? role, bool? isActive, int page, int limit)
    {
        var query = Set.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(e => EF.Functions.ILike(e.Login, pattern) || EF.Functions.ILike(e.FullName, pattern));
        }

        if (role.HasValue)
            query = query.Where(e => e.Role == role.Value);

        if (isActive.HasValue)
            query = query.Where(e => e.IsActive == isActive.Value);

        var total = await query.CountAsync();

        var items = await query
            .OrderBy(e => e.FullName)
            .ThenBy(e => e.Login)
            .Skip((page - 1) * limit)
            .Take(limit)
            .AsNoTracking()
            .ToListAsync();

        return (items, total);
    }

    /// <inheritdoc />
    public async Task<int> CountActiveAdmins() =>
        await Set.CountAsync(e => e.IsActive && e.Role == EmployeeRole.Admin);
}
