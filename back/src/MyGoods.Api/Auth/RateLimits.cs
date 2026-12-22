using System.Threading.RateLimiting;

namespace MyGoods.Api.Auth;

/// <summary>
/// Лимиты частоты запросов к эндпоинтам входа: сколько запросов в минуту можно сделать с одного IP.
/// </summary>
public static class RateLimits
{
    /// <summary>
    /// Политика для POST /auth/login.
    /// </summary>
    public const string Login = "login";

    /// <summary>
    /// Политика для POST /auth/refresh.
    /// </summary>
    public const string Refresh = "refresh";

    /// <summary>
    /// Попыток входа в минуту с одного IP. Человеку хватает с запасом, перебору — нет.
    /// </summary>
    public const int LoginPerMinute = 10;

    /// <summary>
    /// Обновлений сессии в минуту с одного IP: фронт обновляет её при открытии каждой вкладки и раз в 15 минут.
    /// </summary>
    public const int RefreshPerMinute = 30;

    /// <summary>
    /// Фиксированное окно в одну минуту, отдельное для каждого IP. Лишние запросы не ждут в очереди, а сразу получают 429.
    /// </summary>
    /// <param name="context">Текущий запрос</param>
    /// <param name="permitPerMinute">Сколько запросов в минуту разрешено</param>
    public static RateLimitPartition<string> PerIp(HttpContext context, int permitPerMinute) =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitPerMinute,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            });
}
