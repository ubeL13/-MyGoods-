using MyGoods.Core.Enums;

namespace MyGoods.Core.Entities;

/// <summary>Сотрудник магазина — учётная запись для входа в систему.</summary>
public class Employee
{
    /// <summary>Идентификатор.</summary>
    public Guid Id { get; set; }

    /// <summary>Логин для входа (хранится в нижнем регистре, уникальный).</summary>
    public required string Login { get; set; }

    /// <summary>Имя и фамилия сотрудника.</summary>
    public required string FullName { get; set; }

    /// <summary>Хеш пароля с солью. Сам пароль нигде не хранится.</summary>
    public string PasswordHash { get; set; } = string.Empty;

    /// <summary>Роль.</summary>
    public EmployeeRole Role { get; set; }

    /// <summary>Активна ли учётная запись (блокировка вместо удаления).</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Сколько раз подряд ввели неверный пароль. Успешный вход обнуляет.</summary>
    public int FailedLoginCount { get; set; }

    /// <summary>До какого момента вход заблокирован после 5 неудачных попыток (UTC).</summary>
    public DateTime? LockoutUntil { get; set; }

    /// <summary>Дата и время создания (UTC).</summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Дата и время последнего изменения (UTC).</summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
