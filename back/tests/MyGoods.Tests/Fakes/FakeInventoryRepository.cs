using MyGoods.Core.Entities;
using MyGoods.Core.Enums;
using MyGoods.Core.Repositories;

namespace MyGoods.Tests.Fakes;

/// <summary>
/// Заглушка репозитория инвентаризаций: хранит инвентаризации и созданные заявки в списках,
/// как база выдаёт номера 1, 2, 3…
/// </summary>
/// <param name="products">Заглушка товаров — из неё берутся товары категорий</param>
public class FakeInventoryRepository(FakeProductRepository products) : IInventoryRepository
{
    /// <summary>
    /// «Таблица» инвентаризаций.
    /// </summary>
    public List<Inventory> Inventories { get; } = [];

    /// <summary>
    /// Заявки на списание, сохранённые при завершении.
    /// </summary>
    public List<WriteOff> SavedWriteOffs { get; } = [];

    /// <summary>
    /// Имитирует параллельный запрос: в базе инвентаризацию уже завершили или отменили.
    /// </summary>
    public bool AlreadyFinishedInDb { get; set; }

    /// <summary>
    /// Имитирует параллельный запрос: HasInProgress ещё никого не видит, но другая инвентаризация
    /// сохранилась первой, и уникальный индекс в базе отклоняет вторую.
    /// </summary>
    public bool StartedInParallel { get; set; }

    /// <inheritdoc />
    public Task<Inventory> Create(Inventory entity)
    {
        if (entity.Id == Guid.Empty)
            entity.Id = Guid.NewGuid();

        entity.Number = Inventories.Count + 1;
        Inventories.Add(entity);
        return Task.FromResult(entity);
    }

    /// <inheritdoc />
    public async Task<bool> TryStart(Inventory inventory)
    {
        if (StartedInParallel || await HasInProgress())
            return false;

        await Create(inventory);
        return true;
    }

    /// <inheritdoc />
    public Task<List<Inventory>> Read() => Task.FromResult(Inventories.ToList());

    /// <inheritdoc />
    public Task<Inventory?> Read(Guid id) => Task.FromResult(Inventories.FirstOrDefault(i => i.Id == id));

    /// <inheritdoc />
    public Task Update(Inventory entity) => Task.CompletedTask;

    /// <inheritdoc />
    public Task<bool> Delete(Guid id) => Task.FromResult(Inventories.RemoveAll(i => i.Id == id) > 0);

    /// <inheritdoc />
    public Task<(List<Inventory> Items, int Total)> Search(InventoryStatus? status, int page, int limit)
    {
        var found = Inventories.Where(i => status == null || i.Status == status).ToList();
        return Task.FromResult((found.Skip((page - 1) * limit).Take(limit).ToList(), found.Count));
    }

    /// <inheritdoc />
    public Task<bool> HasInProgress() =>
        Task.FromResult(Inventories.Any(i => i.Status == InventoryStatus.InProgress));

    /// <inheritdoc />
    public Task<List<Product>> GetProductsWithStock(List<Guid> categoryIds) =>
        Task.FromResult(products.Products.Where(p => categoryIds.Contains(p.CategoryId)).ToList());

    /// <summary>
    /// Как в базе: если инвентаризация ещё идёт — сохраняет заявки и прибавляет излишки к остаткам,
    /// иначе ничего не меняет.
    /// </summary>
    public Task<bool> SaveCompleted(
        Inventory inventory,
        List<WriteOff> writeOffs,
        List<StockAdjustment> stockAdditions)
    {
        if (AlreadyFinishedInDb)
            return Task.FromResult(false);

        SavedWriteOffs.AddRange(writeOffs);

        foreach (var addition in stockAdditions)
        {
            var product = products.Products.FirstOrDefault(p => p.Id == addition.ProductId);
            if (product == null)
                continue;

            product.RemainingProduct ??= new RemainingProduct { Min = 0 };
            product.RemainingProduct.Quantity += addition.Quantity;
        }

        return Task.FromResult(true);
    }

    /// <inheritdoc />
    public Task<bool> SaveCancelled(Inventory inventory) => Task.FromResult(!AlreadyFinishedInDb);
}
