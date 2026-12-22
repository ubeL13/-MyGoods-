using Microsoft.EntityFrameworkCore;
using MyGoods.Core.Entities;
using MyGoods.Infrastructure.Data;

namespace MyGoods.Infrastructure.Auditing;

/// <summary>
/// Подписывает пакеты записей и после каждого пакета меняет ключ.
/// </summary>
/// <param name="context">Контекст базы</param>
/// <param name="keyFile">Файл с текущим ключом</param>
/// <param name="options">Настройки журнала</param>
public class AuditSigner(AppDbContext context, AuditKeyFile keyFile, AuditOptions options)
{
    private const long SignLock = 7_201_002;

    /// <summary>
    /// Подписывает следующий пакет. Возвращает число записей в нём, 0 — подписывать нечего.
    /// </summary>
    /// <param name="cancellationToken">Отмена</param>
    public async Task<int> SignNext(CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await context.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({SignLock})", cancellationToken);

        var last = await context.AuditBatches.AsNoTracking()
            .OrderByDescending(b => b.Number)
            .FirstOrDefaultAsync(cancellationToken);
        var state = keyFile.Read();

        // Сбой между подписью и сменой ключа: пакет уже в базе, а ключ старый. Доводим смену до конца
        if (last != null && last.Number == state.Number)
        {
            if (!AuditCrypto.SameMac(AuditCrypto.SignBatch(last, state.Key), last.Mac))
                throw new AuditIntegrityException($"Пакет {last.Number} подписан не текущим ключом: журнал или файл ключа подменены.");

            keyFile.Advance(state);
            state = keyFile.Read();
        }

        var number = (last?.Number ?? 0) + 1;
        if (state.Number != number)
            throw new AuditIntegrityException(
                $"В базе последний пакет {number - 1}, а ключ ждёт пакет {state.Number}: пакеты удалены или ключ от другой базы.");

        var lastId = last?.LastId ?? 0;
        var records = await context.AuditRecords.AsNoTracking()
            .Where(r => r.Id > lastId)
            .OrderBy(r => r.Id)
            .Take(options.BatchSize)
            .ToListAsync(cancellationToken);
        if (records.Count == 0)
            return 0;

        // Перед подписью пересчитываем цепочку: испорченные записи подписывать нельзя
        var hash = last?.LastHash ?? AuditCrypto.Genesis;
        foreach (var record in records)
        {
            if (record.Id != ++lastId || record.PrevHash != hash || AuditCrypto.HashRecord(record) != record.Hash)
                throw new AuditIntegrityException($"Цепочка журнала нарушена около записи {lastId}, пакет не подписан.");

            hash = record.Hash;
        }

        var batch = new AuditBatch
        {
            Number = number,
            FirstId = records[0].Id,
            LastId = records[^1].Id,
            LastHash = hash,
            SignedAt = AuditCrypto.UtcNow(),
            PrevMac = last?.Mac ?? AuditCrypto.Genesis,
            Mac = string.Empty
        };
        batch.Mac = AuditCrypto.SignBatch(batch, state.Key);

        context.AuditBatches.Add(batch);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        // Сначала пакет в базе, потом смена ключа: наоборот при сбое пакет остался бы без подписи навсегда
        keyFile.Advance(state);
        return records.Count;
    }
}
