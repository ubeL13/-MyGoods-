namespace MyGoods.Dto.Analytics;

/// <summary>
/// Движение товара по дням за период.
/// </summary>
/// <param name="DateFrom">Первый день периода</param>
/// <param name="DateTo">Последний день периода</param>
/// <param name="Days">Каждый день периода (включая дни без движения)</param>
/// <param name="Totals">Итоги за период</param>
public record MovementsDto(DateOnly DateFrom, DateOnly DateTo, List<DailyMovementDto> Days, MovementTotalsDto Totals);

/// <summary>
/// Движение за один день.
/// </summary>
/// <param name="Date">День (UTC)</param>
/// <param name="SuppliesCount">Количество принятых поставок</param>
/// <param name="ReceivedQuantity">Принято на склад, шт.</param>
/// <param name="OrdersCount">Количество отправленных заказов</param>
/// <param name="ShippedQuantity">Отправлено со склада, шт.</param>
/// <param name="WriteOffsCount">Количество одобренных списаний</param>
/// <param name="WrittenOffQuantity">Списано со склада, шт.</param>
public record DailyMovementDto(
    DateOnly Date,
    int SuppliesCount,
    int ReceivedQuantity,
    int OrdersCount,
    int ShippedQuantity,
    int WriteOffsCount,
    int WrittenOffQuantity);

/// <summary>
/// Итоги движения за период.
/// </summary>
public record MovementTotalsDto(
    int SuppliesCount,
    int ReceivedQuantity,
    int OrdersCount,
    int ShippedQuantity,
    int WriteOffsCount,
    int WrittenOffQuantity);
    