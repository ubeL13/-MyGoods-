using MyGoods.Infrastructure.Auditing;
using MyGoods.Infrastructure.Data;

namespace MyGoods.Api.Auditing;

/// <summary>
/// Пишет в журнал изменения, которые сотрудник запросил, а система отклонила: неверные данные, конфликт, ошибка сервера.
/// Текст ошибки не пишем, в нём могут быть данные покупателя, — только адрес действия и код ответа.
/// </summary>
/// <param name="next">Следующий обработчик</param>
/// <param name="logger">Логгер</param>
public class RejectedRequestMiddleware(RequestDelegate next, ILogger<RejectedRequestMiddleware> logger)
{
    /// <summary>
    /// Обрабатывает запрос.
    /// </summary>
    /// <param name="context">Запрос</param>
    /// <param name="scopeFactory">Нужен, чтобы писать событие отдельной транзакцией</param>
    public async Task InvokeAsync(HttpContext context, IServiceScopeFactory scopeFactory)
    {
        // Запоминаем заранее: обработчик ошибок сбрасывает сведения о маршруте
        var route = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText;
        var id = Guid.TryParse(context.Request.RouteValues["id"]?.ToString(), out var value) ? value : (Guid?)null;

        await next(context);

        var status = context.Response.StatusCode;
        if (route == null || status < 400 || HttpMethods.IsGet(context.Request.Method))
            return;

        // 401 и 403 пишет SecurityLog. Анонимные запросы и 429 — только в консоль: иначе журнал можно забить мусором
        if (status is 401 or 403 or 429 || context.User.Identity?.IsAuthenticated != true)
            return;

        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().WriteAuditEvent(new AuditEvent
            {
                Action = "request.rejected",
                EntityId = id,
                Result = "rejected",
                Details = { ["route"] = $"{context.Request.Method} {route}", ["status"] = status }
            });
        }
        catch (Exception exception)
        {
            // Ответ уже ушёл, а данные не изменились: сообщаем в лог, запрос не ломаем
            logger.LogError(exception, "Не удалось записать в журнал отклонённый запрос {Route}", route);
        }
    }
}
