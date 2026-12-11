using Microsoft.AspNetCore.Identity;
using MyGoods.Core.Entities;

namespace MyGoods.Application.Helpers;

/// <summary>
/// Хеширование и проверка паролей сотрудников.
/// Используется стандартный PasswordHasher из ASP.NET Core Identity: PBKDF2 с солью и многими итерациями,
/// поэтому одинаковые пароли дают разные хеши, а подбор по хешу очень медленный.
/// </summary>
public static class PasswordHelper
{
    /// <summary>
    /// Минимальная длина пароля.
    /// </summary>
    public const int MinLength = 8;

    private static readonly PasswordHasher<Employee> Hasher = new();

    /// <summary>
    /// Возвращает хеш пароля для сохранения в базе.
    /// </summary>
    /// <param name="employee">Сотрудник</param>
    /// <param name="password">Пароль в открытом виде</param>
    public static string Hash(Employee employee, string password) =>
        Hasher.HashPassword(employee, password);

    /// <summary>
    /// Проверяет пароль по сохранённому хешу.
    /// </summary>
    /// <param name="employee">Сотрудник с сохранённым хешем</param>
    /// <param name="password">Введённый пароль</param>
    public static bool Verify(Employee employee, string password) =>
        !string.IsNullOrEmpty(employee.PasswordHash)
        && Hasher.VerifyHashedPassword(employee, employee.PasswordHash, password) != PasswordVerificationResult.Failed;
}
