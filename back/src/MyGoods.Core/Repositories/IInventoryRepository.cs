using MyGoods.Core.Entities;
using MyGoods.Core.Enums;

namespace MyGoods.Core.Repositories;

/// <summary>
/// Репозиторий инвентаризаций.
/// </summary>
public interface IInventoryRepository : IRepository<Inventory>
{
    /// <summary>
    /// Список инвентаризаций с фильтром по статусу и пагинацией; новые сверху.
    /// </summary>
    /// <param name="status">Статус (необязательно)</param>
    /// <param name="page">Номер страницы (с 1)</param>
    /// <param name="limit">Инвентаризаций на странице</param>
    Task<(List<Inventory> Items, int Total)> Search(InventoryStatus? status, int page, int limit);

    /// <summary>
    /// Идёт ли уже незавершённая инвентаризация. Одновременно может идти только одна:
    /// иначе товар попадёт сразу в две инвентаризации — например, «Одежда» и её подкатегория «Куртки».
    /// </summary>
    Task<bool> HasInProgress();

    /// <summary>
    /// Сохраняет новую инвентаризацию, если другая ещё не идёт. В отличие от HasInProgress
    /// защищает и от двух одновременных запросов: решает уникальный индекс в базе.
    /// </summary>
    /// <param name="inventory">Инвентаризация со статусом «Идёт пересчёт»</param>
    /// <returns>True — начата; false — другая уже идёт, ничего не сохранено</returns>
    Task<bool> TryStart(Inventory inventory);

    /// <summary>
    /// Товары указанных категорий вместе с остатками.
    /// </summary>
    /// <param name="categoryIds">Категории</param>
    Task<List<Product>> GetProductsWithStock(List<Guid> categoryIds);

    /// <summary>
    /// В одной транзакции завершает инвентаризацию, сохраняет заявки на списание недостачи
    /// и сразу прибавляет к остаткам найденные излишки.
    /// Если инвентаризацию уже завершили или отменили (например, параллельным запросом), ничего не меняется.
    /// </summary>
    /// <param name="inventory">Инвентаризация со статусом «Завершена» и ссылками на заявки</param>
    /// <param name="writeOffs">Новые заявки на списание</param>
    /// <param name="stockAdditions">Найденные излишки: на сколько прибавить к остатку</param>
    /// <returns>True — завершена; false — уже не в статусе «Идёт пересчёт»</returns>
    Task<bool> SaveCompleted(Inventory inventory, List<WriteOff> writeOffs, List<StockAdjustment> stockAdditions);

    /// <summary>
    /// Отменяет инвентаризацию, если она ещё идёт.
    /// </summary>
    /// <param name="inventory">Инвентаризация со статусом «Отменена»</param>
    /// <returns>True — отменена; false — уже не в статусе «Идёт пересчёт»</returns>
    Task<bool> SaveCancelled(Inventory inventory);
}

/// <summary>
/// Прибавка к остатку товара: найденный при инвентаризации излишек.
/// </summary>
/// <param name="ProductId">Товар</param>
/// <param name="Quantity">На сколько штук увеличить остаток</param>
public record StockAdjustment(Guid ProductId, int Quantity);
