namespace MyGoods.Core.Enums;

/// <summary>
/// Статус инвентаризации.
/// </summary>
public enum InventoryStatus
{
    /// <summary>
    /// Идёт пересчёт: кладовщик вносит фактическое количество.
    /// </summary>
    InProgress = 1,

    /// <summary>
    /// Завершена: на недостачи созданы заявки на списание.
    /// </summary>
    Completed = 2,

    /// <summary>
    /// Отменена до завершения, ничего не создавалось.
    /// </summary>
    Cancelled = 3
}
