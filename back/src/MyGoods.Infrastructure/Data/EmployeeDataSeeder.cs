using Microsoft.EntityFrameworkCore;
using MyGoods.Application.Helpers;
using MyGoods.Core.Entities;
using MyGoods.Core.Enums;

namespace MyGoods.Infrastructure.Data;

/// <summary>
/// Класс-сидер первого администратора. Логин и пароль берутся из конфигурации
/// (user-secrets или переменные окружения), а не из кода — в репозитории паролей нет.
/// </summary>
public static class EmployeeDataSeeder
{
    /// <summary>
    /// Создаёт администратора, если сотрудников ещё нет и в конфигурации заданы логин и пароль.
    /// </summary>
    /// <param name="db">Контекст базы данных</param>
    /// <param name="login">Логин администратора (Seed:AdminLogin)</param>
    /// <param name="password">Пароль администратора (Seed:AdminPassword)</param>
    /// <param name="hashPassword">Функция хеширования пароля</param>
    /// <returns>True — администратор создан; false — сотрудники уже есть или настройки не заданы</returns>
    public static async Task<bool> SeedAsync(
        AppDbContext db, string? login, string? password, Func<Employee, string, string> hashPassword)
    {
        if (await db.Employees.AnyAsync())
            return false;

        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
            return false;

        var now = DateTime.UtcNow;
        var admin = new Employee
        {
            Login = login.Trim().ToLowerInvariant(),
            FullName = "Администратор",
            Role = EmployeeRole.Admin,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        };
        admin.PasswordHash = hashPassword(admin, password);

        db.Employees.Add(admin);
        await db.SaveChangesAsync();
        return true;
    }

    /// <summary>
    /// Создаёт тестовых менеджера и кладовщика для разработки, если заданы их пароли.
    /// Вызывается только в Development, в Production тестовых учёток быть не должно.
    /// </summary>
    /// <param name="db">Контекст базы данных</param>
    /// <param name="managerLogin">Логин менеджера (по умолчанию manager)</param>
    /// <param name="managerPassword">Пароль менеджера (Seed:ManagerPassword)</param>
    /// <param name="storekeeperLogin">Логин кладовщика (по умолчанию storekeeper)</param>
    /// <param name="storekeeperPassword">Пароль кладовщика (Seed:StorekeeperPassword)</param>
    /// <param name="hashPassword">Функция хеширования пароля</param>
    public static async Task SeedDevelopmentUsersAsync(
        AppDbContext db,
        string? managerLogin,
        string? managerPassword,
        string? storekeeperLogin,
        string? storekeeperPassword,
        Func<Employee, string, string> hashPassword)
    {
        await EnsureEmployeeAsync(db, managerLogin ?? "manager", managerPassword,
            "Менеджер", EmployeeRole.Manager, hashPassword);
        await EnsureEmployeeAsync(db, storekeeperLogin ?? "storekeeper", storekeeperPassword,
            "Кладовщик", EmployeeRole.Storekeeper, hashPassword);
    }

    /// <summary>
    /// Создаёт сотрудника, если такого логина ещё нет и пароль задан.
    /// </summary>
    private static async Task EnsureEmployeeAsync(
        AppDbContext db,
        string login,
        string? password,
        string fullName,
        EmployeeRole role,
        Func<Employee, string, string> hashPassword)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < PasswordHelper.MinLength)
            return;

        var normalized = login.Trim().ToLowerInvariant();
        if (await db.Employees.AnyAsync(e => e.Login == normalized))
            return;

        var now = DateTime.UtcNow;
        var employee = new Employee
        {
            Login = normalized,
            FullName = fullName,
            Role = role,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        };
        employee.PasswordHash = hashPassword(employee, password);

        db.Employees.Add(employee);
        await db.SaveChangesAsync();
    }
}
