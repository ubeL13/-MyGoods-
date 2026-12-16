using MyGoods.Core.Entities;
using MyGoods.Core.Enums;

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
    /// Список сотрудников с поиском по логину или имени, фильтрами по роли и активности; по имени.
    /// </summary>
    /// <param name="search">Часть логина или имени (необязательно)</param>
    /// <param name="role">Роль (необязательно)</param>
    /// <param name="isActive">Активность (необязательно)</param>
    /// <param name="page">Номер страницы (с 1)</param>
    /// <param name="limit">Сотрудников на странице</param>
    Task<(List<Employee> Items, int Total)> Search(string? search, EmployeeRole? role, bool? isActive, int page, int limit);

    /// <summary>
    /// Сколько активных администраторов.
    /// </summary>
    Task<int> CountActiveAdmins();
}
