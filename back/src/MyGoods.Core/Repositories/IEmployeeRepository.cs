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
}
