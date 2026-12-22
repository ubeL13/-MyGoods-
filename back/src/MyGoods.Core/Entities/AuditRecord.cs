namespace MyGoods.Core.Entities;

/// <summary>
/// Запись журнала действий. Записи связаны в цепочку: хеш каждой считается вместе с хешем предыдущей.
/// </summary>
public class AuditRecord
{
    /// <summary>
    /// Порядковый номер без пропусков: дыра в номерах означает удалённую запись.
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// Момент записи (UTC, с точностью до микросекунд, как хранит PostgreSQL).
    /// </summary>
    public DateTime OccurredAt { get; set; }

    /// <summary>
    /// Кто выполнил действие. Пусто — система или вход неизвестного пользователя.
    /// </summary>
    public Guid? ActorId { get; set; }

    /// <summary>
    /// Роль на момент действия.
    /// </summary>
    public string? ActorRole { get; set; }

    /// <summary>
    /// Идентификатор HTTP-запроса: объединяет записи одного действия.
    /// </summary>
    public string? RequestId { get; set; }

    /// <summary>
    /// Действие, например order.created.
    /// </summary>
    public required string Action { get; set; }

    /// <summary>
    /// Тип объекта, например Order.
    /// </summary>
    public string? EntityType { get; set; }

    /// <summary>
    /// Идентификатор объекта.
    /// </summary>
    public Guid? EntityId { get; set; }

    /// <summary>
    /// Результат: ok или rejected.
    /// </summary>
    public required string Result { get; set; }

    /// <summary>
    /// Что изменилось, JSON. Хранится как текст: jsonb переставил бы ключи, и хеш перестал бы сходиться.
    /// </summary>
    public required string Details { get; set; }

    /// <summary>
    /// Хеш предыдущей записи.
    /// </summary>
    public required string PrevHash { get; set; }

    /// <summary>
    /// SHA-256 от хеша предыдущей записи и содержимого этой.
    /// </summary>
    public required string Hash { get; set; }
}
