using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using MyGoods.Infrastructure.Data;

namespace MyGoods.Infrastructure.Auditing;

/// <summary>
/// Проверяет журнал: цепочку хешей, подписи пакетов и соответствие текущего ключа.
/// </summary>
/// <param name="context">Контекст базы</param>
/// <param name="keyFile">Файл с текущим ключом</param>
public class AuditVerifier(AppDbContext context, AuditKeyFile keyFile)
{
    /// <summary>
    /// Итог проверки.
    /// </summary>
    /// <param name="Records">Сколько записей проверено</param>
    /// <param name="Batches">Сколько пакетов проверено</param>
    /// <param name="Unsigned">Сколько последних записей ещё не подписано</param>
    /// <param name="OldestUnsigned">Время самой старой неподписанной записи</param>
    /// <param name="Problems">Найденные нарушения</param>
    public record Report(long Records, long Batches, long Unsigned, DateTime? OldestUnsigned, List<string> Problems);

    /// <summary>
    /// Проверяет журнал целиком.
    /// </summary>
    /// <param name="initialKey">Начальный ключ проверяющего; без него подписи не проверяются</param>
    public async Task<Report> Verify(byte[]? initialKey)
    {
        // Один снимок базы: записи, добавленные во время проверки, не дадут ложных ошибок
        await using var transaction = await context.Database.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead);

        var problems = new List<string>();
        var batches = await context.AuditBatches.AsNoTracking().OrderBy(b => b.Number).ToListAsync();

        var key = initialKey;
        var expectedMac = AuditCrypto.Genesis;
        long expectedNumber = 1, expectedFirst = 1;
        foreach (var batch in batches)
        {
            if (batch.Number != expectedNumber)
            {
                problems.Add($"Пакеты: ожидался {expectedNumber}, найден {batch.Number} — пакет удалён.");
                for (; key != null && expectedNumber < batch.Number; expectedNumber++)
                    key = AuditCrypto.NextKey(key);
            }
            else
            {
                if (batch.FirstId != expectedFirst)
                    problems.Add($"Пакет {batch.Number}: начинается с записи {batch.FirstId}, ожидалась {expectedFirst}.");
                if (batch.PrevMac != expectedMac)
                    problems.Add($"Пакет {batch.Number}: не связан с предыдущим пакетом.");
            }

            if (key != null)
            {
                key = AuditCrypto.NextKey(key);
                if (!AuditCrypto.SameMac(AuditCrypto.SignBatch(batch, key), batch.Mac))
                    problems.Add($"Пакет {batch.Number} (записи {batch.FirstId}–{batch.LastId}): имитовставка не сходится.");
            }

            expectedNumber = batch.Number + 1;
            expectedFirst = batch.LastId + 1;
            expectedMac = batch.Mac;
        }

        CheckCurrentKey(key, expectedNumber, problems);

        var ends = batches.GroupBy(b => b.LastId).ToDictionary(g => g.Key, g => g.First());
        var signedTo = batches.Count > 0 ? batches[^1].LastId : 0;
        long count = 0, unsigned = 0, expectedId = 1;
        DateTime? oldestUnsigned = null;
        var hash = AuditCrypto.Genesis;
        await foreach (var record in context.AuditRecords.AsNoTracking().OrderBy(r => r.Id).AsAsyncEnumerable())
        {
            count++;
            if (record.Id != expectedId)
                problems.Add(record.Id - expectedId == 1
                    ? $"Запись {expectedId} удалена."
                    : $"Записи {expectedId}–{record.Id - 1} удалены.");
            else if (record.PrevHash != hash)
                problems.Add($"Запись {record.Id}: не связана с предыдущей.");

            if (AuditCrypto.HashRecord(record) != record.Hash)
                problems.Add($"Запись {record.Id} ({record.Action}): содержимое изменено, хеш не сходится.");

            if (ends.TryGetValue(record.Id, out var batch) && batch.LastHash != record.Hash)
                problems.Add($"Запись {record.Id}: хеш отличается от подписанного в пакете {batch.Number}.");

            if (record.Id > signedTo)
            {
                unsigned++;
                oldestUnsigned ??= record.OccurredAt;
            }

            expectedId = record.Id + 1;
            hash = record.Hash;
        }

        if (signedTo >= expectedId)
            problems.Add($"Записи {expectedId}–{signedTo} удалены с конца журнала: они есть в подписанных пакетах.");

        return new Report(count, batches.Count, unsigned, oldestUnsigned, problems);
    }

    /// <summary>
    /// Сверяет файл ключа с последним пакетом: так видно, что с конца удалили целые пакеты.
    /// </summary>
    private void CheckCurrentKey(byte[]? lastKey, long nextNumber, List<string> problems)
    {
        if (!keyFile.Exists)
        {
            if (nextNumber > 1)
                problems.Add($"Нет файла текущего ключа ({keyFile.Path}): удаление последних пакетов проверить нельзя.");
            return;
        }

        var state = keyFile.Read();

        // Допустимо отставание на один: сервер подписал пакет и прямо сейчас меняет ключ
        var lagging = state.Number == nextNumber - 1;
        if (state.Number > nextNumber)
            problems.Add($"Удалены последние пакеты: ключ ждёт пакет {state.Number}, а в базе последний {nextNumber - 1}.");
        else if (state.Number != nextNumber && !lagging)
            problems.Add($"Файл ключа устарел: ждёт пакет {state.Number}, а в базе последний {nextNumber - 1}.");
        else if (lastKey != null && !CryptographicOperations.FixedTimeEquals(
                     state.Key, lagging ? lastKey : AuditCrypto.NextKey(lastKey)))
            problems.Add("Текущий ключ не получен из начального: файл ключа подменён или указан не тот начальный ключ.");
    }
}
