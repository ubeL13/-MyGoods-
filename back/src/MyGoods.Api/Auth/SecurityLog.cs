using System.IdentityModel.Tokens.Jwt;
using MyGoods.Infrastructure.Auditing;
using MyGoods.Infrastructure.Data;

namespace MyGoods.Api.Auth;

/// <summary>
/// Журнал событий безопасности: входы, отказы в доступе, превышение лимита запросов, действия с сотрудниками.
/// Пишется в отдельную категорию логов «MyGoods.Security», каждое событие — одна строка:
/// что случилось, кто (логин из токена), с какого IP, над кем и подробности.
/// </summary>
/// <param name="loggerFactory">Фабрика логгеров</param>
/// <param name="scopeFactory">Нужен, чтобы писать событие отдельной транзакцией</param>
public class SecurityLog(ILoggerFactory loggerFactory, IServiceScopeFactory scopeFactory)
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
    /// Записывает событие в консольный лог и в журнал действий (таблица AuditRecords).
    /// В журнал идут только идентификаторы: без логина, IP и текста, который ввёл пользователь.
    /// </summary>
    /// <param name="context">Текущий запрос</param>
    /// <param name="eventName">Имя события, например login_failed</param>
    /// <param name="employeeId">Сотрудник, о котором событие, если он известен</param>
    /// <param name="rejected">Действие отклонено</param>
    /// <param name="target">Над кем действие — для консольного лога</param>
    /// <param name="details">Подробности — для консольного лога</param>
    /// <param name="user">Логин — для консольного лога</param>
    /// <param name="actorId">Кто действовал, если в запросе ещё нет токена (успешный вход)</param>
    /// <param name="actorRole">Его роль</param>
    public async Task WriteToJournal(
        HttpContext context,
        string eventName,
        Guid? employeeId = null,
        bool rejected = true,
        string? target = null,
        string? details = null,
        string? user = null,
        Guid? actorId = null,
        string? actorRole = null)
    {
        Write(context, eventName, target, details, rejected ? LogLevel.Warning : LogLevel.Information, user);

        // Отдельный контекст: в контексте запроса могли остаться несохранённые изменения
        await using var scope = scopeFactory.CreateAsyncScope();
        var auditEvent = new AuditEvent
        {
            Action = $"security.{eventName}",
            EntityType = employeeId == null ? null : "Employee",
            EntityId = employeeId,
            Result = rejected ? "rejected" : "ok",
            ActorId = actorId,
            ActorRole = actorRole
        };
        // Шаблон маршрута, а не адрес: в адресе может оказаться введённый текст
        if (context.GetEndpoint() is RouteEndpoint endpoint)
            auditEvent.Details["route"] = $"{context.Request.Method} {endpoint.RoutePattern.RawText}";

        await scope.ServiceProvider.GetRequiredService<AppDbContext>().WriteAuditEvent(auditEvent);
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
