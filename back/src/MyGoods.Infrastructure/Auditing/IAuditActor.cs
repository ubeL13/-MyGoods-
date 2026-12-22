namespace MyGoods.Infrastructure.Auditing;

/// <summary>
/// Кто выполняет текущий запрос.
/// </summary>
public interface IAuditActor
{
    /// <summary>
    /// Идентификатор сотрудника, если он вошёл.
    /// </summary>
    Guid? Id { get; }

    /// <summary>
    /// Роль сотрудника; вне HTTP-запроса — System.
    /// </summary>
    string? Role { get; }

    /// <summary>
    /// Идентификатор HTTP-запроса.
    /// </summary>
    string? RequestId { get; }
}
