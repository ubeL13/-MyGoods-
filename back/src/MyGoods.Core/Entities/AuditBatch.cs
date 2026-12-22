namespace MyGoods.Core.Entities;

/// <summary>
/// Пакет записей журнала, подписанный имитовставкой. У каждого пакета свой ключ.
/// </summary>
public class AuditBatch
{
    /// <summary>
    /// Номер пакета, с единицы без пропусков. Он же номер ключа.
    /// </summary>
    public long Number { get; set; }

    /// <summary>
    /// Первая запись пакета.
    /// </summary>
    public long FirstId { get; set; }

    /// <summary>
    /// Последняя запись пакета.
    /// </summary>
    public long LastId { get; set; }

    /// <summary>
    /// Хеш последней записи: через цепочку он зависит от всех записей пакета.
    /// </summary>
    public required string LastHash { get; set; }

    /// <summary>
    /// Момент подписи (UTC).
    /// </summary>
    public DateTime SignedAt { get; set; }

    /// <summary>
    /// Имитовставка предыдущего пакета.
    /// </summary>
    public required string PrevMac { get; set; }

    /// <summary>
    /// Имитовставка HMAC-SHA256 этого пакета.
    /// </summary>
    public required string Mac { get; set; }
}
