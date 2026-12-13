namespace MyGoods.Application.Exceptions;

/// <summary>
/// Слишком много запросов: например, вход заблокирован после нескольких неудачных попыток (HTTP 429).
/// </summary>
/// <param name="message">Текст ошибки для клиента</param>
public class TooManyRequestsException(string message) : Exception(message);
