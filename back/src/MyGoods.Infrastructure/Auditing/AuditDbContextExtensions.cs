using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using MyGoods.Core.Entities;
using MyGoods.Infrastructure.Data;

namespace MyGoods.Infrastructure.Auditing;

/// <summary>
/// Запись в журнал изменений, сделанных через ExecuteUpdate: EF их не отслеживает,
/// поэтому репозиторий сообщает о них сам. Вызывать внутри транзакции.
/// </summary>
public static class AuditDbContextExtensions
{
    /// <summary>
    /// Изменение остатка: читает строку после UPDATE (она заблокирована этой транзакцией) и вычисляет прежние значения.
    /// </summary>
    /// <param name="context">Контекст базы</param>
    /// <param name="productId">Товар</param>
    /// <param name="quantity">На сколько изменилось количество</param>
    /// <param name="reserved">На сколько изменился резерв</param>
    public static async Task AuditStock(this AppDbContext context, Guid productId, int quantity = 0, int reserved = 0)
    {
        var now = await context.RemainingProducts
            .Where(r => r.ProductId == productId)
            .Select(r => new { r.Quantity, r.Reserved })
            .SingleAsync();

        var changes = new JsonObject();
        if (quantity != 0)
            changes["Quantity"] = AuditInterceptor.Change(now.Quantity - quantity, now.Quantity);
        if (reserved != 0)
            changes["Reserved"] = AuditInterceptor.Change(now.Reserved - reserved, now.Reserved);

        context.AuditEvent("stock.changed", nameof(RemainingProduct), productId, new JsonObject { ["changes"] = changes });
    }

    /// <summary>
    /// Смена статуса документа.
    /// </summary>
    /// <param name="context">Контекст базы</param>
    /// <param name="type">Тип документа</param>
    /// <param name="id">Идентификатор документа</param>
    /// <param name="before">Прежний статус</param>
    /// <param name="after">Новый статус</param>
    public static void AuditStatus(this AppDbContext context, Type type, Guid id, Enum before, Enum after) =>
        context.AuditEvent(
            $"{AuditCatalog.For(type).Name}.{after.ToString().ToLowerInvariant()}",
            type.Name,
            id,
            new JsonObject { ["changes"] = new JsonObject { ["Status"] = AuditInterceptor.Change(before, after) } });

    /// <summary>
    /// Произвольное действие.
    /// </summary>
    /// <param name="context">Контекст базы</param>
    /// <param name="action">Действие</param>
    /// <param name="entityType">Тип объекта</param>
    /// <param name="entityId">Идентификатор объекта</param>
    /// <param name="details">Подробности без чувствительных данных</param>
    public static void AuditEvent(
        this AppDbContext context, string action, string entityType, Guid entityId, JsonObject details) =>
        context.Audit.Add(
            new AuditEvent { Action = action, EntityType = entityType, EntityId = entityId, Details = details },
            RequireTransaction(context));

    /// <summary>
    /// Записывает отдельное событие, не связанное с изменением данных: вход, отказ в доступе, отклонённый запрос.
    /// </summary>
    /// <param name="context">Новый контекст базы</param>
    /// <param name="auditEvent">Событие</param>
    public static async Task WriteAuditEvent(this AppDbContext context, AuditEvent auditEvent)
    {
        await using var transaction = await context.Database.BeginTransactionAsync();
        context.Audit.Add(auditEvent, transaction.TransactionId);
        await transaction.CommitAsync();
    }

    private static Guid RequireTransaction(AppDbContext context) =>
        context.Database.CurrentTransaction?.TransactionId
        ?? throw new InvalidOperationException("Изменение через ExecuteUpdate нужно выполнять в транзакции, иначе журнал его не увидит.");
}
