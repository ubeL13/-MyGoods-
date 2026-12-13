using Microsoft.EntityFrameworkCore;
using MyGoods.Core.Entities;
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
    public async Task<Employee?> GetByRefreshTokenHash(string refreshTokenHash) =>
        await Set.FirstOrDefaultAsync(e => e.RefreshTokenHash == refreshTokenHash);
}
