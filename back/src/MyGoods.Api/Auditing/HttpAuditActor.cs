using System.IdentityModel.Tokens.Jwt;
using MyGoods.Api.Auth;
using MyGoods.Infrastructure.Auditing;

namespace MyGoods.Api.Auditing;

/// <summary>
/// Берёт сотрудника для журнала из токена текущего запроса.
/// </summary>
/// <param name="accessor">Доступ к текущему запросу</param>
public class HttpAuditActor(IHttpContextAccessor accessor) : IAuditActor
{
    /// <inheritdoc />
    public Guid? Id =>
        Guid.TryParse(accessor.HttpContext?.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var id) ? id : null;

    /// <inheritdoc />
    public string? Role => accessor.HttpContext == null
        ? "System"
        : accessor.HttpContext.User.FindFirst(JwtTokenService.RoleClaim)?.Value;

    /// <inheritdoc />
    public string? RequestId => accessor.HttpContext?.TraceIdentifier;
}
