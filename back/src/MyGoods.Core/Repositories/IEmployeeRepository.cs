using MyGoods.Core.Entities;

namespace MyGoods.Core.Repositories;

/// <summary>
/// Репозиторий сотрудников.
/// </summary>
public interface IEmployeeRepository : IRepository<Employee>
{
    /// <summary>
    /// Сотрудник по логину (без учёта регистра) или null.
    /// </summary>
    /// <param name="login">Логин</param>
    Task<Employee?> GetByLogin(string login);

    /// <summary>
    /// Сотрудник по хешу refresh-токена или null (сессии нет, она отозвана или истекла).
    /// </summary>
    /// <param name="refreshTokenHash">Хеш refresh-токена</param>
    Task<Employee?> GetByRefreshTokenHash(string refreshTokenHash);
}
