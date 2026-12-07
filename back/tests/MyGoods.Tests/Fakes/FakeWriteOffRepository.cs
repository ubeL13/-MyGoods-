using MyGoods.Core.Entities;
using MyGoods.Core.Enums;
using MyGoods.Core.Repositories;

namespace MyGoods.Tests.Fakes;

/// <summary>
/// Заглушка репозитория заявок на списание: хранит заявки в списке и, как база, выдаёт номера 1, 2, 3…
/// </summary>
public class FakeWriteOffRepository : IWriteOffRepository
{
    /// <summary>
    /// «Таблица» заявок.
    /// </summary>
    public List<WriteOff> WriteOffs { get; } = [];

    /// <summary>
    /// Имитирует параллельный запрос: в базе заявку уже рассмотрели,
    /// поэтому условный UPDATE «только если на рассмотрении» ничего не изменит.
    /// </summary>
    public bool AlreadyReviewedInDb { get; set; }

    /// <inheritdoc />
    public Task<WriteOff> Create(WriteOff entity)
    {
        if (entity.Id == Guid.Empty)
            entity.Id = Guid.NewGuid();

        entity.Number = WriteOffs.Count + 1;
        WriteOffs.Add(entity);
        return Task.FromResult(entity);
    }

    /// <inheritdoc />
    public Task<List<WriteOff>> Read() => Task.FromResult(WriteOffs.ToList());

    /// <inheritdoc />
    public Task<WriteOff?> Read(Guid id) => Task.FromResult(WriteOffs.FirstOrDefault(w => w.Id == id));

    /// <inheritdoc />
    public Task Update(WriteOff entity) => Task.CompletedTask;

    /// <inheritdoc />
    public Task<bool> Delete(Guid id) => Task.FromResult(WriteOffs.RemoveAll(w => w.Id == id) > 0);

    /// <summary>
    /// Как в базе: фильтр по статусу и причине; поиск здесь не нужен — он проверяется в SQL.
    /// </summary>
    public Task<(List<WriteOff> Items, int Total)> Search(
        WriteOffStatus? status, WriteOffReason? reason, string? search, int page, int limit)
    {
        var found = WriteOffs
            .Where(w => status == null || w.Status == status)
            .Where(w => reason == null || w.Reason == reason)
            .ToList();

        return Task.FromResult((found.Skip((page - 1) * limit).Take(limit).ToList(), found.Count));
    }

    /// <summary>
    /// Как в базе: списывает товар, только если доступного (на складе минус резерв) хватает.
    /// </summary>
    public Task<WriteOffApproveResult> SaveApproved(WriteOff writeOff)
    {
        if (AlreadyReviewedInDb)
            return Task.FromResult(WriteOffApproveResult.AlreadyReviewed);

        var stock = writeOff.Product?.RemainingProduct;
        if (stock == null || stock.Available < writeOff.Quantity)
            return Task.FromResult(WriteOffApproveResult.NotEnoughStock);

        stock.Quantity -= writeOff.Quantity;
        return Task.FromResult(WriteOffApproveResult.Approved);
    }

    /// <inheritdoc />
    public Task<bool> SaveRejected(WriteOff writeOff) => Task.FromResult(!AlreadyReviewedInDb);
}
