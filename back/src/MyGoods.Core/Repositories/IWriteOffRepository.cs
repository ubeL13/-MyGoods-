using MyGoods.Core.Entities;
using MyGoods.Core.Enums;

namespace MyGoods.Core.Repositories;

/// <summary>Репозиторий заявок на списание.</summary>
public interface IWriteOffRepository : IRepository<WriteOff>
{
    Task<(List<WriteOff> Items, int Total)> Search(WriteOffStatus? status, WriteOffReason? reason, string? search, int page, int limit);

    /// <summary>
    /// В одной транзакции переводит заявку из «На рассмотрении» в «Одобрена» и списывает товар со склада,
    /// если доступного (на складе минус резерв под заказы) хватает. Иначе ничего не меняется.
    /// </summary>
    /// <param name="writeOff">Заявка со статусом «Одобрена»</param>
    /// <returns>Одобрена; уже рассмотрена (например, параллельным запросом); не хватает доступного товара</returns>
    Task<WriteOffApproveResult> SaveApproved(WriteOff writeOff);

    /// <summary>
    /// Переводит заявку из «На рассмотрении» в «Отклонена». Остаток не меняется.
    /// Если заявку уже рассмотрели, ничего не меняется.
    /// </summary>
    /// <param name="writeOff">Заявка со статусом «Отклонена» и причиной</param>
    /// <returns>True — отклонена; false — заявка уже рассмотрена</returns>
    Task<bool> SaveRejected(WriteOff writeOff);
}

/// <summary>Результат одобрения заявки на списание в базе.</summary>
public enum WriteOffApproveResult
{
    /// <summary>Заявка одобрена, товар списан.</summary>
    Approved = 1,

    /// <summary>Заявку уже одобрили или отклонили — ничего не изменено.</summary>
    AlreadyReviewed = 2,

    /// <summary>Доступного товара (на складе минус резерв) меньше, чем в заявке, — ничего не изменено.</summary>
    NotEnoughStock = 3
}

