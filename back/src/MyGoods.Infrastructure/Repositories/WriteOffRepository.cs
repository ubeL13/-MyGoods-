using Microsoft.EntityFrameworkCore;
using MyGoods.Core.Entities;
using MyGoods.Core.Enums;
using MyGoods.Core.Repositories;
using MyGoods.Infrastructure.Auditing;
using MyGoods.Infrastructure.Data;

namespace MyGoods.Infrastructure.Repositories;

/// <summary>Репозиторий заявок на списание.</summary>
public class WriteOffRepository(AppDbContext dbContext) : Repository<WriteOff>(dbContext), IWriteOffRepository
{
    public async Task<(List<WriteOff> Items, int Total)> Search(WriteOffStatus? status, WriteOffReason? reason, string? search, int page, int limit)
    {
        var query = Set.AsQueryable();

        if (status.HasValue)
            query = query.Where(w => w.Status == status.Value);

        if (reason.HasValue)
            query = query.Where(w => w.Reason == reason.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var text = search.Trim();
            var pattern = $"%{text}%";

            if (int.TryParse(text, out var number))
                query = query.Where(w => w.Number == number || EF.Functions.ILike(w.Product!.Name, pattern) || EF.Functions.ILike(w.Product!.Sku, pattern));
            else
                query = query.Where(w => EF.Functions.ILike(w.Product!.Name, pattern) || EF.Functions.ILike(w.Product!.Sku, pattern));
        }

        var total = await query.CountAsync();

        var items = await query
            .OrderByDescending(w => w.CreatedAt)
            .ThenByDescending(w => w.Number)
            .Skip((page - 1) * limit)
            .Take(limit)
            .Include(w => w.Product)
            .AsNoTracking()
            .ToListAsync();

        return (items, total);
    }

    public override async Task<WriteOff?> Read(Guid id) =>
        await Set
            .Include(w => w.Product)
                .ThenInclude(p => p!.RemainingProduct)
            .FirstOrDefaultAsync(w => w.Id == id);

    /// <inheritdoc />
    public async Task<WriteOffApproveResult> SaveApproved(WriteOff writeOff)
    {
        await using var transaction = await DbContext.Database.BeginTransactionAsync();

        // Сначала «занимаем» заявку: UPDATE сработает, только если она ещё на рассмотрении.
        // Строка блокируется до конца транзакции, поэтому при двойном «Одобрить» второй запрос
        // дождётся первого, увидит «Одобрена» и не спишет товар повторно.
        if (!await TryLeavePending(writeOff))
        {
            await transaction.RollbackAsync();
            return WriteOffApproveResult.AlreadyReviewed;
        }

        // Списываем одним UPDATE с условием «доступного хватает»: зарезервированный под заказы товар
        // списать нельзя, и остаток не уйдёт в минус даже при параллельных заказах и списаниях
        var quantity = writeOff.Quantity;
        var updated = await DbContext.RemainingProducts
            .Where(r => r.ProductId == writeOff.ProductId && r.Quantity - r.Reserved >= quantity)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.Quantity, r => r.Quantity - quantity));

        if (updated == 0)
        {
            await transaction.RollbackAsync();

            // Остаток мог измениться другим запросом — перечитываем, чтобы текст ошибки был с актуальными цифрами
            if (writeOff.Product?.RemainingProduct != null)
                await DbContext.Entry(writeOff.Product.RemainingProduct).ReloadAsync();

            return WriteOffApproveResult.NotEnoughStock;
        }

        await DbContext.AuditStock(writeOff.ProductId, quantity: -quantity);

        await transaction.CommitAsync();
        return WriteOffApproveResult.Approved;
    }

    /// <inheritdoc />
    public async Task<bool> SaveRejected(WriteOff writeOff)
    {
        await using var transaction = await DbContext.Database.BeginTransactionAsync();

        if (!await TryLeavePending(writeOff))
        {
            await transaction.RollbackAsync();
            return false;
        }

        await transaction.CommitAsync();
        return true;
    }

    /// <summary>
    /// Записывает результат рассмотрения одним условным UPDATE — только если заявка ещё «На рассмотрении».
    /// Статус, дата и причина отклонения пишутся вместе: у отклонённой заявки есть причина, и по отдельности
    /// статус без причины не прошёл бы проверки.
    /// </summary>
    /// <param name="writeOff">Заявка с новым статусом, датой рассмотрения и (для отклонения) причиной</param>
    /// <returns>True — записано; false — заявка уже рассмотрена</returns>
    private async Task<bool> TryLeavePending(WriteOff writeOff)
    {
        var status = writeOff.Status;
        var reviewedAt = writeOff.ReviewedAt;
        var rejectionReason = writeOff.RejectionReason;

        var updated = await DbContext.WriteOffs
            .Where(w => w.Id == writeOff.Id && w.Status == WriteOffStatus.Pending)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Status, status)
                .SetProperty(x => x.ReviewedAt, reviewedAt)
                .SetProperty(x => x.RejectionReason, rejectionReason));

        if (updated == 1)
            DbContext.AuditStatus(typeof(WriteOff), writeOff.Id, WriteOffStatus.Pending, status);

        return updated == 1;
    }
}