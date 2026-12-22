using System.IdentityModel.Tokens.Jwt;

namespace MyGoods.Api.Auth;

/// <summary>
/// Журнал событий безопасности: входы, отказы в доступе, превышение лимита запросов, действия с сотрудниками.
/// Пишется в отдельную категорию логов «MyGoods.Security», каждое событие — одна строка:
/// что случилось, кто (логин из токена), с какого IP, над кем и подробности.
/// </summary>
/// <param name="loggerFactory">Фабрика логгеров</param>
public class SecurityLog(ILoggerFactory loggerFactory)
{
    /// <summary>
    /// Категория логов, по которой журнал можно отфильтровать или настроить уровень в appsettings.
    /// </summary>
    public const string Category = "MyGoods.Security";

    private readonly ILogger _logger = loggerFactory.CreateLogger(Category);

    /// <summary>
    /// Записывает событие безопасности.
    /// </summary>
    /// <param name="context">Текущий запрос: из него берутся пользователь и IP</param>
    /// <param name="eventName">Короткое имя события, например login_failed</param>
    /// <param name="target">Над кем действие (логин или id), если есть</param>
    /// <param name="details">Подробности</param>
    /// <param name="level">Уровень: подозрительное — Warning, обычное — Information</param>
    /// <param name="user">Кто действовал, если в запросе ещё нет токена (например, логин при входе)</param>
    public void Write(
        HttpContext context,
        string eventName,
        string? target = null,
        string? details = null,
        LogLevel level = LogLevel.Information,
        string? user = null)
    {
        _logger.Log(
            level,
            "Security {Event}: user={User} ip={Ip} target={Target} path={Path} {Details}",
            eventName,
            Clean(user ?? CurrentLogin(context)),
            context.Connection.RemoteIpAddress?.ToString() ?? "-",
            Clean(target),
            context.Request.Path.Value,
            Clean(details));
    }

    /// <summary>
    /// Логин вошедшего сотрудника из токена или «-» для анонимного запроса.
    /// </summary>
    private static string CurrentLogin(HttpContext context) =>
        context.User.FindFirst(JwtTokenService.LoginClaim)?.Value
        ?? context.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
        ?? "-";

    /// <summary>
    /// Убирает переводы строк и обрезает длину: в лог попадает ввод пользователя (логин),
    /// и он не должен подделывать соседние записи журнала.
    /// </summary>
    private static string Clean(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "-";

        var oneLine = value.Replace('\r', ' ').Replace('\n', ' ').Trim();
        return oneLine.Length <= 100 ? oneLine : oneLine[..100] + "…";
    }
}
