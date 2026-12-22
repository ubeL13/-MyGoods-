using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using MyGoods.Core.Entities;

namespace MyGoods.Infrastructure.Auditing;

/// <summary>
/// Расчёт хешей, имитовставок и ключей журнала. Одни и те же функции используют запись, подпись и проверка.
/// </summary>
public static class AuditCrypto
{
    /// <summary>
    /// Размер ключа в байтах.
    /// </summary>
    public const int KeyBytes = 32;

    /// <summary>
    /// «Предыдущее» значение для самой первой записи и первого пакета.
    /// </summary>
    public static readonly string Genesis = new('0', 64);

    /// <summary>
    /// Хеш записи: SHA-256(хеш предыдущей + все поля этой).
    /// </summary>
    /// <param name="record">Запись с заполненным PrevHash</param>
    public static string HashRecord(AuditRecord record) =>
        Convert.ToHexStringLower(SHA256.HashData(Pack(
            "mygoods-audit-record-v1",
            record.PrevHash,
            record.Id.ToString(CultureInfo.InvariantCulture),
            FormatTime(record.OccurredAt),
            record.ActorId?.ToString(),
            record.ActorRole,
            record.RequestId,
            record.Action,
            record.EntityType,
            record.EntityId?.ToString(),
            record.Result,
            record.Details)));

    /// <summary>
    /// Имитовставка пакета: HMAC-SHA256 на ключе этого пакета.
    /// </summary>
    /// <param name="batch">Пакет с заполненным PrevMac</param>
    /// <param name="key">Ключ пакета</param>
    public static string SignBatch(AuditBatch batch, byte[] key) =>
        Convert.ToHexStringLower(HMACSHA256.HashData(key, Pack(
            "mygoods-audit-batch-v1",
            batch.PrevMac,
            batch.Number.ToString(CultureInfo.InvariantCulture),
            batch.FirstId.ToString(CultureInfo.InvariantCulture),
            batch.LastId.ToString(CultureInfo.InvariantCulture),
            batch.LastHash,
            FormatTime(batch.SignedAt))));

    /// <summary>
    /// Ключ следующего пакета. По нему нельзя восстановить предыдущий, поэтому украденный
    /// текущий ключ не позволяет переподписать старые пакеты.
    /// </summary>
    /// <param name="key">Текущий ключ</param>
    public static byte[] NextKey(byte[] key) =>
        HMACSHA256.HashData(key, "mygoods-audit-next-key-v1"u8);

    /// <summary>
    /// Сравнение имитовставок за постоянное время.
    /// </summary>
    /// <param name="left">Первая имитовставка</param>
    /// <param name="right">Вторая имитовставка</param>
    public static bool SameMac(string left, string right) =>
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(left), Encoding.UTF8.GetBytes(right));

    /// <summary>
    /// Текущее время с точностью PostgreSQL (микросекунды): иначе после чтения из базы хеш не сойдётся.
    /// </summary>
    public static DateTime UtcNow()
    {
        var now = DateTime.UtcNow;
        return new DateTime(now.Ticks - now.Ticks % TimeSpan.TicksPerMicrosecond, DateTimeKind.Utc);
    }

    private static string FormatTime(DateTime time) =>
        time.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss.ffffff'Z'", CultureInfo.InvariantCulture);

    /// <summary>
    /// Склеивает поля как «длина:значение,», пустое поле — «-,». Без длины разные наборы полей
    /// могли бы дать одинаковую строку, а значит и одинаковый хеш.
    /// </summary>
    private static byte[] Pack(params string?[] fields)
    {
        var text = new StringBuilder();
        foreach (var field in fields)
        {
            if (field == null)
                text.Append("-,");
            else
                text.Append(Encoding.UTF8.GetByteCount(field)).Append(':').Append(field).Append(',');
        }

        return Encoding.UTF8.GetBytes(text.ToString());
    }
}
