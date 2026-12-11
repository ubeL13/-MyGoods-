using MyGoods.Core.Enums;

namespace MyGoods.Core.Entities;

/// <summary>Инвентаризация товаров одной категории (с подкатегориями).</summary>
public class Inventory
{
    /// <summary>Идентификатор инвентаризации.</summary>
    public Guid Id { get; set; }

    /// <summary>Человекочитаемый номер (генерируется базой).</summary>
    public int Number { get; set; }

    /// <summary>Идентификатор категории, по которой проводится пересчёт.</summary>
    public Guid CategoryId { get; set; }

    /// <summary>Категория.</summary>
    public Category? Category { get; set; }

    /// <summary>Статус инвентаризации.</summary>
    public InventoryStatus Status { get; set; } = InventoryStatus.InProgress;

    /// <summary>Кто проводит (имя сотрудника).</summary>
    public required string CreatedBy { get; set; }

    /// <summary>Комментарий.</summary>
    public string? Comment { get; set; }

    /// <summary>Дата и время начала (UTC).</summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Дата и время завершения или отмены (UTC).</summary>
    public DateTime? CompletedAt { get; set; }

    /// <summary>Позиции: товары категории с ожидаемым и фактическим количеством.</summary>
    public ICollection<InventoryItem> Items { get; set; } = new List<InventoryItem>();
}
