namespace MyGoods.Infrastructure.Auditing;

/// <summary>
/// Настройки журнала действий (раздел Audit).
/// </summary>
public class AuditOptions
{
    /// <summary>
    /// Сколько записей закрывают пакет.
    /// </summary>
    public int BatchSize { get; set; } = 100;

    /// <summary>
    /// Через сколько секунд после первой неподписанной записи пакет закрывается, даже если он неполный.
    /// </summary>
    public int BatchSeconds { get; set; } = 10;

    /// <summary>
    /// Файл с текущим ключом подписи. По умолчанию — .mygoods/audit-key.json в домашней папке, вне репозитория и базы.
    /// </summary>
    public string KeyFile { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".mygoods", "audit-key.json");
}
