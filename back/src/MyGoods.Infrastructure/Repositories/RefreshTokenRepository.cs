using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using MyGoods.Core.Entities;
using MyGoods.Core.Repositories;
using MyGoods.Infrastructure.Auditing;
using MyGoods.Infrastructure.Data;

namespace MyGoods.Infrastructure.Repositories;

/// <summary>
/// Репозиторий refresh-токенов.
/// </summary>
/// <param name="dbContext">Контекст базы данных</param>
public class RefreshTokenRepository(AppDbContext dbContext) : IRefreshTokenRepository
{
    /// <inheritdoc />
    public async Task<RefreshToken?> GetByHash(string tokenHash) =>
        await dbContext.RefreshTokens
            .Include(t => t.Employee)
            .FirstOrDefaultAsync(t => t.TokenHash == tokenHash);

    /// <inheritdoc />
    public async Task<RefreshToken?> GetById(Guid id) =>
        await dbContext.RefreshTokens.FirstOrDefaultAsync(t => t.Id == id);

    /// <inheritdoc />
    public async Task Create(RefreshToken token)
    {
        await dbContext.RefreshTokens.AddAsync(token);
        await dbContext.SaveChangesAsync();
    }

    /// <inheritdoc />
    public async Task Update(RefreshToken token)
    {
        if (dbContext.Entry(token).State == EntityState.Detached)
            dbContext.RefreshTokens.Update(token);

        await dbContext.SaveChangesAsync();
    }

    /// <inheritdoc />
    public async Task RevokeAll(Guid employeeId, DateTime revokedAt)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync();

        var revoked = await dbContext.RefreshTokens
            .Where(t => t.EmployeeId == employeeId && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, revokedAt));

        if (revoked > 0)
            dbContext.AuditEvent("session.all_revoked", nameof(Employee), employeeId, new JsonObject { ["sessions"] = revoked });

        await transaction.CommitAsync();
    }
}
