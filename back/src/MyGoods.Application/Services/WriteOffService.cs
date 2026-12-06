using MyGoods.Application.Exceptions;
using MyGoods.Application.Helpers;
using MyGoods.Core.Entities;
using MyGoods.Core.Enums;
using MyGoods.Core.Repositories;
using MyGoods.Dto;
using MyGoods.Dto.Services;
using MyGoods.Dto.WriteOffs;

namespace MyGoods.Application.Services;

/// <summary>Сервис заявок на списание: проверяет правила, оформляет, одобряет и отклоняет заявки.</summary>
public class WriteOffService(
    IWriteOffRepository writeOffRepository,
    IProductRepository productRepository) : IWriteOffService
{
    public async Task<PagedResult<WriteOffDto>> GetList(WriteOffQueryDto query)
    {
        WriteOffStatus? status = string.IsNullOrWhiteSpace(query.Status) ? null : Enum.Parse<WriteOffStatus>(query.Status);
        WriteOffReason? reason = string.IsNullOrWhiteSpace(query.Reason) ? null : Enum.Parse<WriteOffReason>(query.Reason);
        
        var (items, total) = await writeOffRepository.Search(status, reason, query.Search, query.Page, query.Limit);
        var totalPages = (int)Math.Ceiling(total / (double)query.Limit);

        return new PagedResult<WriteOffDto>(
            items.Select(MapperHelper.ToDto).ToList(),
            new PageMeta(query.Page, query.Limit, total, totalPages));
    }

    public async Task<WriteOffDto> GetById(Guid id) =>
        MapperHelper.ToDto(await GetWriteOff(id));

    public async Task<WriteOffDto> Create(WriteOffCreateDto dto)
    {
        var reason = Enum.Parse<WriteOffReason>(dto.Reason);

        // Проверка обязательного комментария для причины "Другое"
        if (reason == WriteOffReason.Other && string.IsNullOrWhiteSpace(dto.Comment))
            throw new ValidationException("Для причины «Другое» комментарий обязателен.");

        var product = await productRepository.Read(dto.ProductId!.Value)
            ?? throw new ValidationException("Товар не найден.");

        // Проверка: нельзя списать больше, чем доступно (за вычетом резерва)
        if (product.RemainingProduct == null || product.RemainingProduct.Available < dto.Quantity)
            throw new ConflictException($"Недостаточно товара «{product.Name}» для списания. Доступно: {product.RemainingProduct?.Available ?? 0}.");

        var writeOff = new WriteOff
        {
            Id = Guid.NewGuid(),
            ProductId = product.Id,
            Quantity = dto.Quantity,
            Reason = reason,
            Comment = string.IsNullOrWhiteSpace(dto.Comment) ? null : dto.Comment.Trim(),
            Status = WriteOffStatus.Pending,
            CreatedBy = dto.CreatedBy.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        await writeOffRepository.Create(writeOff);
        
        // Чтобы вернуть DTO с названием товара, привязываем его в памяти
        writeOff.Product = product; 

        return MapperHelper.ToDto(writeOff);
    }

    /// <inheritdoc />
    public async Task<WriteOffDto> Approve(Guid id)
    {
        var writeOff = await GetWriteOff(id);
        EnsurePending(writeOff);

        writeOff.Approve();

        // Статус и списание остатка сохраняются в одной транзакции: либо всё, либо ничего
        var result = await writeOffRepository.SaveApproved(writeOff);
        if (result == WriteOffApproveResult.AlreadyReviewed)
            throw new ConflictException($"Заявка №{writeOff.Number} уже рассмотрена.");

        if (result == WriteOffApproveResult.NotEnoughStock)
            throw new ConflictException(DescribeShortage(writeOff));

        return MapperHelper.ToDto(writeOff);
    }

    /// <inheritdoc />
    public async Task<WriteOffDto> Reject(Guid id, WriteOffRejectDto dto)
    {
        var writeOff = await GetWriteOff(id);
        EnsurePending(writeOff);

        var reason = dto.Reason.Trim();
        if (reason.Length == 0)
            throw new ValidationException("Укажите причину отклонения.");

        writeOff.Reject(reason);

        if (!await writeOffRepository.SaveRejected(writeOff))
            throw new ConflictException($"Заявка №{writeOff.Number} уже рассмотрена.");

        return MapperHelper.ToDto(writeOff);
    }

    /// <summary>
    /// Находит заявку или бросает NotFoundException.
    /// </summary>
    /// <param name="id">Идентификатор заявки</param>
    private async Task<WriteOff> GetWriteOff(Guid id) =>
        await writeOffRepository.Read(id)
            ?? throw new NotFoundException($"Заявка на списание с id {id} не найдена.");

    /// <summary>
    /// Рассмотреть можно только заявку «На рассмотрении»: из «Одобрена» и «Отклонена» переходов нет.
    /// Проверка здесь — для понятного сообщения; от гонки двух запросов защищает условный UPDATE в репозитории.
    /// </summary>
    /// <param name="writeOff">Заявка</param>
    private static void EnsurePending(WriteOff writeOff)
    {
        if (writeOff.Status != WriteOffStatus.Pending)
            throw new ConflictException(
                $"Заявка №{writeOff.Number} уже {(writeOff.Status == WriteOffStatus.Approved ? "одобрена" : "отклонена")}.");
    }

    /// <summary>
    /// Текст о нехватке: сколько списать, сколько доступно и сколько в резерве под заказы.
    /// </summary>
    /// <param name="writeOff">Заявка</param>
    private static string DescribeShortage(WriteOff writeOff)
    {
        var stock = writeOff.Product?.RemainingProduct;
        var text = $"Нельзя списать {writeOff.Quantity} шт. «{writeOff.Product?.Name}»: доступно {stock?.Available ?? 0}";
        return stock?.Reserved > 0
            ? text + $", ещё {stock.Reserved} шт. в резерве под заказы — их списать нельзя."
            : text + ".";
    }
}