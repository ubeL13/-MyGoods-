namespace MyGoods.Infrastructure.Auditing;

/// <summary>
/// Журнал или ключ не сходятся с ожидаемым состоянием: возможна подмена.
/// </summary>
/// <param name="message">Что именно не сошлось</param>
public class AuditIntegrityException(string message) : Exception(message);
