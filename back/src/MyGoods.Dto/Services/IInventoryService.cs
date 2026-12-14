using MyGoods.Dto.Inventories;

namespace MyGoods.Dto.Services;

/// <summary>
/// Сервис инвентаризации: пересчёт товаров категории и заявки на списание недостачи.
/// </summary>
public interface IInventoryService
{
    /// <summary>
    /// Список инвентаризаций с фильтром по статусу; новые сверху.
    /// </summary>
    /// <param name="query">Параметры списка</param>
    Task<PagedResult<InventoryListItemDto>> GetList(InventoryQueryDto query);

    /// <summary>
    /// Инвентаризация с позициями. Если нет — NotFoundException (404).
    /// </summary>
    /// <param name="id">Идентификатор инвентаризации</param>
    Task<InventoryDto> GetById(Guid id);

    /// <summary>
    /// Начинает инвентаризацию: берёт товары категории и подкатегорий и запоминает их текущий остаток.
    /// По одной категории одновременно может идти только одна инвентаризация (иначе 409).
    /// </summary>
    /// <param name="dto">Категория, кто проводит, комментарий</param>
    Task<InventoryDto> Start(InventoryCreateDto dto);

    /// <summary>
    /// Вносит фактическое количество по товарам (можно частями и исправлять до завершения).
    /// </summary>
    /// <param name="id">Идентификатор инвентаризации</param>
    /// <param name="dto">Товары и их фактическое количество</param>
    Task<InventoryDto> Count(Guid id, InventoryCountDto dto);

    /// <summary>
    /// Завершает инвентаризацию: на каждую недостачу создаётся заявка на списание (причина «Утрата»).
    /// Остатки меняются только после одобрения этих заявок. Не всё пересчитано — 400; уже завершена — 409.
    /// </summary>
    /// <param name="id">Идентификатор инвентаризации</param>
    Task<InventoryDto> Complete(Guid id);

    /// <summary>
    /// Отменяет незавершённую инвентаризацию. Заявки не создаются.
    /// </summary>
    /// <param name="id">Идентификатор инвентаризации</param>
    Task<InventoryDto> Cancel(Guid id);
}
