using MyGoods.Core.Entities;
using MyGoods.Core.Repositories;
using MyGoods.Core.Enums;

namespace MyGoods.Tests.Fakes;

/// <summary>
/// Заглушка репозитория сотрудников: хранит сотрудников в обычном списке вместо базы.
/// </summary>
public class FakeEmployeeRepository : IEmployeeRepository
{
    /// <summary>
    /// «Таблица» сотрудников.
    /// </summary>
    public List<Employee> Employees { get; } = [];

    /// <inheritdoc />
    public Task<Employee> Create(Employee entity)
    {
        if (entity.Id == Guid.Empty)
            entity.Id = Guid.NewGuid();

        Employees.Add(entity);
        return Task.FromResult(entity);
    }

    /// <inheritdoc />
    public Task<List<Employee>> Read() => Task.FromResult(Employees.ToList());

    /// <inheritdoc />
    public Task<Employee?> Read(Guid id) => Task.FromResult(Employees.FirstOrDefault(e => e.Id == id));

    /// <inheritdoc />
    public Task Update(Employee entity) => Task.CompletedTask;

    /// <inheritdoc />
    public Task<bool> Delete(Guid id) => Task.FromResult(Employees.RemoveAll(e => e.Id == id) > 0);

    /// <inheritdoc />
    public Task<Employee?> GetByLogin(string login)
    {
        var normalized = login.Trim().ToLowerInvariant();
        return Task.FromResult(Employees.FirstOrDefault(e => e.Login == normalized));
    }
    
    /// <inheritdoc />
    public Task<(List<Employee> Items, int Total)> Search(
        string? search, EmployeeRole? role, bool? isActive, int page, int limit)
    {
        var found = Employees
            .Where(e => role == null || e.Role == role)
            .Where(e => isActive == null || e.IsActive == isActive)
            .ToList();

        return Task.FromResult((found.Skip((page - 1) * limit).Take(limit).ToList(), found.Count));
    }

    /// <inheritdoc />
    public Task<int> CountActiveAdmins() =>
        Task.FromResult(Employees.Count(e => e.IsActive && e.Role == EmployeeRole.Admin));
}
