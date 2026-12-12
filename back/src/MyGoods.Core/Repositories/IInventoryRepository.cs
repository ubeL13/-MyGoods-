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
    /// Идёт ли уже незавершённая инвентаризация по этой категории.
    /// </summary>
    /// <param name="categoryId">Идентификатор категории</param>
    Task<bool> HasInProgress(Guid categoryId);

    /// <summary>
    /// Товары указанных категорий вместе с остатками.
    /// </summary>
    /// <param name="categoryIds">Категории</param>
    Task<List<Product>> GetProductsWithStock(List<Guid> categoryIds);

    /// <summary>
    /// В одной транзакции завершает инвентаризацию и сохраняет заявки на списание недостачи.
    /// Если инвентаризацию уже завершили или отменили (например, параллельным запросом), ничего не меняется.
    /// </summary>
    /// <param name="inventory">Инвентаризация со статусом «Завершена» и ссылками на заявки</param>
    /// <param name="writeOffs">Новые заявки на списание</param>
    /// <returns>True — завершена; false — уже не в статусе «Идёт пересчёт»</returns>
    Task<bool> SaveCompleted(Inventory inventory, List<WriteOff> writeOffs);

    /// <summary>
    /// Отменяет инвентаризацию, если она ещё идёт.
    /// </summary>
    /// <param name="inventory">Инвентаризация со статусом «Отменена»</param>
    /// <returns>True — отменена; false — уже не в статусе «Идёт пересчёт»</returns>
    Task<bool> SaveCancelled(Inventory inventory);
}
