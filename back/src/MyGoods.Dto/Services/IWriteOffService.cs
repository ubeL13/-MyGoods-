using MyGoods.Dto;
using MyGoods.Dto.WriteOffs;

namespace MyGoods.Dto.Services;

/// <summary>
/// Сервис заявок на списание: оформление, список, карточка, одобрение и отклонение.
/// </summary>
public interface IWriteOffService
{
    Task<PagedResult<WriteOffDto>> GetList(WriteOffQueryDto query);
    Task<WriteOffDto> GetById(Guid id);
    Task<WriteOffDto> Create(WriteOffCreateDto dto);

    /// <summary>
    /// Одобряет заявку: товар списывается со склада, если доступного (на складе минус резерв) хватает.
    /// Заявки нет — NotFoundException (404); уже рассмотрена или не хватает товара — ConflictException (409).
    /// </summary>
    /// <param name="id">Идентификатор заявки</param>
    /// <returns>Одобренная заявка</returns>
    Task<WriteOffDto> Approve(Guid id);

    /// <summary>
    /// Отклоняет заявку с причиной. Остаток не меняется. Уже рассмотрена — ConflictException (409).
    /// </summary>
    /// <param name="id">Идентификатор заявки</param>
    /// <param name="dto">Причина отклонения</param>
    /// <returns>Отклонённая заявка</returns>
    Task<WriteOffDto> Reject(Guid id, WriteOffRejectDto dto);
}