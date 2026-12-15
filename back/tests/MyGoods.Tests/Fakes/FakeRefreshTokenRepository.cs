using MyGoods.Core.Entities;
using MyGoods.Core.Repositories;

namespace MyGoods.Tests.Fakes;

/// <summary>
/// Заглушка репозитория refresh-токенов: хранит цепочку сессий в списке.
/// </summary>
/// <param name="employees">Заглушка сотрудников — к токену подставляется владелец</param>
public class FakeRefreshTokenRepository(FakeEmployeeRepository employees) : IRefreshTokenRepository
{
    /// <summary>
    /// «Таблица» refresh-токенов.
    /// </summary>
    public List<RefreshToken> Tokens { get; } = [];

    /// <inheritdoc />
    public Task<RefreshToken?> GetByHash(string tokenHash)
    {
        var token = Tokens.FirstOrDefault(t => t.TokenHash == tokenHash);
        if (token != null)
            token.Employee ??= employees.Employees.FirstOrDefault(e => e.Id == token.EmployeeId);

        return Task.FromResult(token);
    }

    /// <inheritdoc />
    public Task<RefreshToken?> GetById(Guid id) =>
        Task.FromResult(Tokens.FirstOrDefault(t => t.Id == id));

    /// <inheritdoc />
    public Task Create(RefreshToken token)
    {
        if (token.Id == Guid.Empty)
            token.Id = Guid.NewGuid();

        token.Employee ??= employees.Employees.FirstOrDefault(e => e.Id == token.EmployeeId);
        Tokens.Add(token);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task Update(RefreshToken token) => Task.CompletedTask;

    /// <inheritdoc />
    public Task RevokeAll(Guid employeeId, DateTime revokedAt)
    {
        foreach (var token in Tokens.Where(t => t.EmployeeId == employeeId && t.RevokedAt == null))
            token.RevokedAt = revokedAt;

        return Task.CompletedTask;
    }
}
