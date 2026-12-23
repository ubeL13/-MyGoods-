using Microsoft.EntityFrameworkCore;
using MyGoods.Core.Entities;
using MyGoods.Core.Enums;
using MyGoods.Core.Repositories;
using MyGoods.Infrastructure.Auditing;
using MyGoods.Infrastructure.Data;
using Npgsql;

namespace MyGoods.Infrastructure.Repositories;

/// <summary>
/// Репозиторий инвентаризаций.
/// </summary>
/// <param name="dbContext">Контекст базы данных</param>
public class InventoryRepository(AppDbContext dbContext) : Repository<Inventory>(dbContext), IInventoryRepository
{
    /// <summary>
    /// Возвращает инвентаризацию вместе с категорией, позициями, товарами и их остатками.
    /// </summary>
    /// <param name="id">Идентификатор инвентаризации</param>
    public override async Task<Inventory?> Read(Guid id) =>
        await Set
            .Include(i => i.Category)
            .Include(i => i.Items)
                .ThenInclude(it => it.Product)
                    .ThenInclude(p => p!.RemainingProduct)
            .FirstOrDefaultAsync(i => i.Id == id);

    /// <inheritdoc />
    public async Task<(List<Inventory> Items, int Total)> Search(InventoryStatus? status, int page, int limit)
    {
        var query = Set.AsQueryable();

        if (status.HasValue)
            query = query.Where(i => i.Status == status.Value);

        var total = await query.CountAsync();

        var items = await query
            .OrderByDescending(i => i.CreatedAt)
            .ThenByDescending(i => i.Number)
            .Skip((page - 1) * limit)
            .Take(limit)
            .Include(i => i.Category)
            .Include(i => i.Items)
            .AsNoTracking()
            .ToListAsync();

        return (items, total);
    }

    /// <inheritdoc />
    public async Task<bool> HasInProgress() =>
        await Set.AnyAsync(i => i.Status == InventoryStatus.InProgress);

    /// <inheritdoc />
    public async Task<bool> TryStart(Inventory inventory)
    {
        try
        {
            await Create(inventory);
            return true;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
                                                  { ConstraintName: AppDbContext.OnlyOneInventoryInProgress })
        {
            return false;
        }
    }

    /// <inheritdoc />
    public async Task<List<Product>> GetProductsWithStock(List<Guid> categoryIds) =>
        await DbContext.Products
            .Where(p => categoryIds.Contains(p.CategoryId))
            .Include(p => p.RemainingProduct)
            .OrderBy(p => p.Sku)
            .ToListAsync();

    /// <inheritdoc />
    public async Task<bool> SaveCompleted(
        Inventory inventory,
        List<WriteOff> writeOffs,
        List<StockAdjustment> stockAdditions)
    {
        await using var transaction = await DbContext.Database.BeginTransactionAsync();

        // Сначала «занимаем» инвентаризацию условным UPDATE: при двойном «Завершить»
        // второй запрос дождётся первого, увидит «Завершена» и не создаст заявки повторно
        if (!await TryLeaveInProgress(inventory))
        {
            await transaction.RollbackAsync();
            return false;
        }

        // Заявки на недостачу и ссылки на них в позициях сохраняются вместе со статусом
        await DbContext.WriteOffs.AddRangeAsync(writeOffs);

        // Излишки сразу увеличивают остаток: недостача идёт через заявку, а лишний товар
        // физически на складе, поэтому учёт надо поправить сразу
        foreach (var addition in stockAdditions)
        {
            var stock = await DbContext.RemainingProducts
                .FirstOrDefaultAsync(r => r.ProductId == addition.ProductId);

            if (stock == null)
                DbContext.RemainingProducts.Add(new RemainingProduct
                {
                    ProductId = addition.ProductId,
                    Quantity = addition.Quantity,
                    Min = 0
                });
            else
                stock.Quantity += addition.Quantity;
        }

        await DbContext.SaveChangesAsync();
        await transaction.CommitAsync();
        return true;
    }

    /// <inheritdoc />
    public async Task<bool> SaveCancelled(Inventory inventory)
    {
        await using var transaction = await DbContext.Database.BeginTransactionAsync();

        if (!await TryLeaveInProgress(inventory))
        {
            await transaction.RollbackAsync();
            return false;
        }

        DbContext.AuditStatus(typeof(Inventory), inventory.Id, InventoryStatus.InProgress, inventory.Status);
        await transaction.CommitAsync();
        return true;
    }

    /// <summary>
    /// Переводит инвентаризацию из «Идёт пересчёт» в новый статус одним условным UPDATE (вместе с датой).
    /// </summary>
    /// <param name="inventory">Инвентаризация с новым статусом и датой завершения</param>
    /// <returns>True — статус изменён; false — инвентаризация уже завершена или отменена</returns>
    private async Task<bool> TryLeaveInProgress(Inventory inventory)
    {
        var status = inventory.Status;
        var completedAt = inventory.CompletedAt;

        var updated = await DbContext.Inventories
            .Where(i => i.Id == inventory.Id && i.Status == InventoryStatus.InProgress)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Status, status)
                .SetProperty(x => x.CompletedAt, completedAt));

        return updated == 1;
    }
}
