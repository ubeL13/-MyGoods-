using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace MyGoods.Infrastructure.Auditing;

/// <summary>
/// Действие, которое попадёт в журнал перед подтверждением транзакции.
/// </summary>
public class AuditEvent
{
    /// <summary>Действие, например order.created.</summary>
    public required string Action { get; set; }

    /// <summary>Тип объекта.</summary>
    public string? EntityType { get; init; }

    /// <summary>Идентификатор объекта.</summary>
    public Guid? EntityId { get; init; }

    /// <summary>Результат: ok или rejected.</summary>
    public string Result { get; init; } = "ok";

    /// <summary>Подробности.</summary>
    public JsonObject Details { get; init; } = [];

    /// <summary>Кто выполнил, если это известно точнее, чем из запроса (например, при входе).</summary>
    public Guid? ActorId { get; init; }

    /// <summary>Роль выполнившего.</summary>
    public string? ActorRole { get; init; }

    /// <summary>Новая сущность: номер документа база присвоит только при сохранении.</summary>
    internal EntityEntry? Added { get; init; }

    /// <summary>Явная транзакция, внутри которой произошло действие.</summary>
    internal Guid? TransactionId { get; set; }
}

/// <summary>
/// Действия текущего контекста базы, ещё не записанные в журнал.
/// </summary>
public class AuditBuffer
{
    private readonly List<AuditEvent> _events = [];

    /// <summary>Добавить действие.</summary>
    /// <param name="auditEvent">Действие</param>
    /// <param name="transactionId">Текущая явная транзакция, если она есть</param>
    public void Add(AuditEvent auditEvent, Guid? transactionId)
    {
        auditEvent.TransactionId = transactionId;
        _events.Add(auditEvent);
    }

    /// <summary>Забрать действия для записи.</summary>
    public List<AuditEvent> Take()
    {
        var events = _events.ToList();
        _events.Clear();
        return events;
    }

    /// <summary>Забыть действия: изменения отменены.</summary>
    public void Clear() => _events.Clear();

    /// <summary>Забыть действия прошлой явной транзакции, которая не была подтверждена.</summary>
    public void ClearTransactional() => _events.RemoveAll(e => e.TransactionId != null);
}
