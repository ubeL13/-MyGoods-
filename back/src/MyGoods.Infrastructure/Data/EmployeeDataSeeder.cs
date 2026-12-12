using Microsoft.EntityFrameworkCore;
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
}
