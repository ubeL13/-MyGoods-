namespace MyGoods.Core.Entities;

/// <summary>Позиция инвентаризации: сколько товара должно быть и сколько насчитали.</summary>
public class InventoryItem
{
    /// <summary>Идентификатор позиции.</summary>
    public Guid Id { get; set; }

    /// <summary>Идентификатор инвентаризации.</summary>
    public Guid InventoryId { get; set; }

    /// <summary>Инвентаризация, к которой относится позиция.</summary>
    public Inventory? Inventory { get; set; }

    /// <summary>Идентификатор товара.</summary>
    public Guid ProductId { get; set; }

    /// <summary>Товар.</summary>
    public Product? Product { get; set; }

    /// <summary>Сколько должно быть по учёту — снимок остатка на момент начала инвентаризации.</summary>
    public int ExpectedQuantity { get; set; }

    /// <summary>Сколько насчитали. Пусто, пока товар не пересчитан.</summary>
    public int? ActualQuantity { get; set; }

    /// <summary>Заявка на списание, созданная на недостачу при завершении.</summary>
    public Guid? WriteOffId { get; set; }

    /// <summary>Заявка на списание недостачи.</summary>
    public WriteOff? WriteOff { get; set; }
}
