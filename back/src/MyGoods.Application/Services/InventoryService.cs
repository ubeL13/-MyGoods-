using MyGoods.Application.Exceptions;
using MyGoods.Application.Helpers;
using MyGoods.Core.Entities;
using MyGoods.Core.Enums;
using MyGoods.Core.Repositories;
using MyGoods.Dto;
using MyGoods.Dto.Inventories;
using MyGoods.Dto.Services;

namespace MyGoods.Application.Services;

/// <summary>
/// Сервис инвентаризации: снимок остатков категории, пересчёт и заявки на списание недостачи.
/// </summary>
/// <param name="inventoryRepository">Репозиторий инвентаризаций</param>
/// <param name="categoryRepository">Репозиторий категорий</param>
public class InventoryService(
    IInventoryRepository inventoryRepository,
    IRepository<Category> categoryRepository) : IInventoryService
{
    private const string AlreadyInProgress = "Уже идёт инвентаризация — завершите или отмените её.";

    /// <inheritdoc />
    public async Task<PagedResult<InventoryListItemDto>> GetList(InventoryQueryDto query)
    {
        InventoryStatus? status = query.Status == null ? null : Enum.Parse<InventoryStatus>(query.Status);
        var (items, total) = await inventoryRepository.Search(status, query.Page, query.Limit);

        var totalPages = (int)Math.Ceiling(total / (double)query.Limit);
        return new PagedResult<InventoryListItemDto>(
            items.Select(MapperHelper.ToListItemDto).ToList(),
            new PageMeta(query.Page, query.Limit, total, totalPages));
    }

    /// <inheritdoc />
    public async Task<InventoryDto> GetById(Guid id) =>
        MapperHelper.ToDto(await GetInventory(id));

    /// <inheritdoc />
    public async Task<InventoryDto> Start(InventoryCreateDto dto)
    {
        var categories = await categoryRepository.Read();
        var category = categories.FirstOrDefault(c => c.Id == dto.CategoryId)
            ?? throw new ValidationException("Категория не найдена.");

        var createdBy = dto.CreatedBy.Trim();
        if (createdBy.Length == 0)
            throw new ValidationException("Укажите, кто проводит инвентаризацию.");

        if (await inventoryRepository.HasInProgress())
            throw new ConflictException(AlreadyInProgress);

        var products = await inventoryRepository.GetProductsWithStock(
            CategoryTreeHelper.WithDescendants(categories, category.Id));

        if (products.Count == 0)
            throw new ValidationException("В этой категории нет товаров.");

        // Только CategoryId: категории загружены без отслеживания, и навигационное свойство
        // заставило бы EF вставить категорию ещё раз
        var inventory = new Inventory
        {
            CategoryId = category.Id,
            CreatedBy = createdBy,
            Comment = string.IsNullOrWhiteSpace(dto.Comment) ? null : dto.Comment.Trim(),
            Status = InventoryStatus.InProgress,
            CreatedAt = DateTime.UtcNow
        };

        // Снимок: сколько каждого товара должно быть по учёту в момент начала.
        // Считаем всё, что физически лежит на складе, включая резерв под заказы и снятые с продажи товары.
        foreach (var product in products)
            inventory.Items.Add(new InventoryItem
            {
                ProductId = product.Id,
                Product = product,
                ExpectedQuantity = product.RemainingProduct?.Quantity ?? 0
            });

        // Проверка выше отвечает сразу, но два одновременных запроса пройдут её оба — второй остановит база
        if (!await inventoryRepository.TryStart(inventory))
            throw new ConflictException(AlreadyInProgress);

        inventory.Category = category;
        return MapperHelper.ToDto(inventory);
    }

    /// <inheritdoc />
    public async Task<InventoryDto> Count(Guid id, InventoryCountDto dto)
    {
        var inventory = await GetInventory(id);
        EnsureInProgress(inventory, "вносить количество в");

        // Пустое количество означает «позиция ещё не посчитана»: по контракту null сбрасывает
        // уже введённое значение, чтобы ошибочную цифру можно было стереть
        var counted = dto.Items.Select(i => i.ProductId!.Value).ToList();

        if (counted.Distinct().Count() != counted.Count)
            throw new ValidationException("Один и тот же товар указан несколько раз.");

        foreach (var row in dto.Items)
        {
            var item = inventory.Items.FirstOrDefault(i => i.ProductId == row.ProductId)
                ?? throw new ValidationException($"Товара с id {row.ProductId} нет в инвентаризации №{inventory.Number}.");

            item.ActualQuantity = row.CountedQuantity;
        }

        await inventoryRepository.Update(inventory);
        return MapperHelper.ToDto(inventory);
    }

    /// <inheritdoc />
    public async Task<InventoryDto> Complete(Guid id)
    {
        var inventory = await GetInventory(id);
        EnsureInProgress(inventory, "завершить");

        var notCounted = inventory.Items.Where(i => i.ActualQuantity == null).ToList();
        if (notCounted.Count > 0)
            throw new ValidationException(
                $"Не пересчитано товаров: {notCounted.Count} — " +
                string.Join(", ", notCounted.Take(5).Select(i => $"«{i.Product?.Name}»")) +
                (notCounted.Count > 5 ? " и другие." : "."));

        // На каждую недостачу — заявка на списание. Остаток уменьшится, только когда администратор её одобрит
        var writeOffs = new List<WriteOff>();
        foreach (var item in inventory.Items.Where(i => i.ActualQuantity < i.ExpectedQuantity))
        {
            var writeOff = new WriteOff
            {
                Id = Guid.NewGuid(),
                ProductId = item.ProductId,
                Quantity = item.ExpectedQuantity - item.ActualQuantity!.Value,
                Reason = WriteOffReason.Lost,
                Comment = $"Недостача по инвентаризации №{inventory.Number}",
                CreatedBy = inventory.CreatedBy,
                Status = WriteOffStatus.Pending,
                CreatedAt = DateTime.UtcNow
            };
            item.WriteOffId = writeOff.Id;
            item.WriteOff = writeOff;
            writeOffs.Add(writeOff);
        }

        inventory.Status = InventoryStatus.Completed;
        inventory.CompletedAt = DateTime.UtcNow;

        // Излишек (посчитали больше, чем по учёту) сразу увеличивает остаток:
        // заявка нужна только на недостачу, лишний товар уже физически на складе
        var stockAdditions = inventory.Items
            .Where(i => i.ActualQuantity > i.ExpectedQuantity)
            .Select(i => new StockAdjustment(
                i.ProductId, i.ActualQuantity!.Value - i.ExpectedQuantity))
            .ToList();

        // Статус, заявки и излишки сохраняются в одной транзакции: либо всё, либо ничего
        if (!await inventoryRepository.SaveCompleted(inventory, writeOffs, stockAdditions))
            throw new ConflictException($"Инвентаризация №{inventory.Number} уже завершена или отменена.");

        return MapperHelper.ToDto(inventory);
    }

    /// <inheritdoc />
    public async Task<InventoryDto> Cancel(Guid id)
    {
        var inventory = await GetInventory(id);
        EnsureInProgress(inventory, "отменить");

        inventory.Status = InventoryStatus.Cancelled;
        inventory.CompletedAt = DateTime.UtcNow;

        if (!await inventoryRepository.SaveCancelled(inventory))
            throw new ConflictException($"Инвентаризация №{inventory.Number} уже завершена или отменена.");

        return MapperHelper.ToDto(inventory);
    }

    /// <summary>
    /// Менять можно только идущую инвентаризацию: из «Завершена» и «Отменена» переходов нет.
    /// </summary>
    /// <param name="inventory">Инвентаризация</param>
    /// <param name="action">Действие для текста ошибки</param>
    private static void EnsureInProgress(Inventory inventory, string action)
    {
        if (inventory.Status != InventoryStatus.InProgress)
            throw new ConflictException(
                $"Нельзя {action} инвентаризацию №{inventory.Number}: она уже " +
                (inventory.Status == InventoryStatus.Completed ? "завершена." : "отменена."));
    }

    /// <summary>
    /// Находит инвентаризацию или бросает NotFoundException.
    /// </summary>
    /// <param name="id">Идентификатор инвентаризации</param>
    private async Task<Inventory> GetInventory(Guid id) =>
        await inventoryRepository.Read(id)
            ?? throw new NotFoundException($"Инвентаризация с id {id} не найдена.");
}
