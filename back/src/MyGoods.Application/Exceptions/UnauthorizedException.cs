namespace MyGoods.Application.Exceptions;

/// <summary>
/// Нет доступа: неверные учётные данные или недействительная сессия (HTTP 401).
/// </summary>
/// <param name="message">Текст ошибки для клиента</param>
public class UnauthorizedException(string message) : Exception(message);
