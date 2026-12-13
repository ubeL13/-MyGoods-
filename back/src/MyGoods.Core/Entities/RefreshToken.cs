namespace MyGoods.Core.Entities;

/// <summary>
/// Refresh-токен сотрудника: в базе хранится только хеш, сам токен — в httpOnly-cookie.
/// Токены связаны в цепочку: при обновлении старый отзывается и ссылается на новый.
/// </summary>
public class RefreshToken
{
    /// <summary>Идентификатор.</summary>
    public Guid Id { get; set; }

    /// <summary>Сотрудник, которому выдан токен.</summary>
    public Guid EmployeeId { get; set; }

    /// <summary>Сотрудник.</summary>
    public Employee? Employee { get; set; }

    /// <summary>Хеш токена (SHA-256 в hex). Сам токен не хранится.</summary>
    public required string TokenHash { get; set; }

    /// <summary>До какого момента действует токен (UTC).</summary>
    public DateTime ExpiresAt { get; set; }

    /// <summary>Когда токен выдан (UTC).</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>Когда токен отозван (UTC). Пусто — токен действует.</summary>
    public DateTime? RevokedAt { get; set; }

    /// <summary>Токен, который заменил этот при обновлении сессии.</summary>
    public Guid? ReplacedByTokenId { get; set; }
}
