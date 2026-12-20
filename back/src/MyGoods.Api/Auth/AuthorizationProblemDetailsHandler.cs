using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Mvc;

namespace MyGoods.Api.Auth;

/// <summary>
/// Ответы на отказ в доступе в формате ProblemDetails: 401 без токена и 403 без нужной роли.
/// </summary>
public class AuthorizationProblemDetailsHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _default = new();

    /// <inheritdoc />
    public async Task HandleAsync(
        RequestDelegate next,
        HttpContext context,
        AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizeResult)
    {
        if (authorizeResult.Challenged)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Требуется вход."
            });
            return;
        }

        if (authorizeResult.Forbidden)
        {
            context.RequestServices.GetRequiredService<SecurityLog>()
                .Write(context, "access_denied", details: $"{context.Request.Method}, нет нужной роли", level: LogLevel.Warning);

            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Status = StatusCodes.Status403Forbidden,
                Title = "Недостаточно прав для этого действия."
            });
            return;
        }

        await _default.HandleAsync(next, context, policy, authorizeResult);
    }
}
