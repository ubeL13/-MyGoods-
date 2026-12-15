using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyGoods.Api.Auth;
using MyGoods.Application.Exceptions;
using MyGoods.Dto.Auth;
using MyGoods.Dto.Services;

namespace MyGoods.Api.Controllers;

/// <summary>
/// Вход сотрудников в систему. Access-токен приходит в теле, refresh-токен — в httpOnly-cookie.
/// </summary>
/// <param name="authService">Сервис входа</param>
[ApiController]
[Route("api/v1/auth")]
public class AuthController(IAuthService authService) : ControllerBase
{
    private const string RefreshCookieName = "mygoods_refresh";

    // Cookie уходит только на эндпоинты входа, а не на каждый запрос к API
    private const string RefreshCookiePath = "/api/v1/auth";

    /// <summary>
    /// Вход по логину и паролю. В ответе — access-токен для заголовка «Authorization: Bearer …»,
    /// refresh-токен кладётся в httpOnly-cookie.
    /// Неверный логин, пароль или заблокированная учётная запись — 401 с одним и тем же текстом.
    /// Пять неудачных попыток подряд — 429, вход заблокирован на 5 минут.
    /// </summary>
    /// <param name="dto">Логин и пароль</param>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType<AuthResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<AuthResponseDto>> Login(LoginDto dto)
    {
        var result = await authService.Login(dto);
        SetRefreshCookie(result.RefreshToken, result.RefreshTokenExpiresAt);
        return Ok(ToResponse(result));
    }

    /// <summary>
    /// Обновляет access-токен по refresh-cookie и выдаёт новый refresh (ротация).
    /// Cookie нет или она недействительна — 401, cookie стирается.
    /// </summary>
    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType<AuthResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponseDto>> Refresh()
    {
        try
        {
            var result = await authService.Refresh(Request.Cookies[RefreshCookieName]);
            SetRefreshCookie(result.RefreshToken, result.RefreshTokenExpiresAt);
            return Ok(ToResponse(result));
        }
        catch (UnauthorizedException ex)
        {
            // Просроченную или отозванную cookie больше не отправляем.
            // Возвращаем ответ здесь, а не бросаем исключение: глобальный обработчик очищает заголовки,
            // и Set-Cookie на удаление потерялся бы.
            DeleteRefreshCookie();
            return Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = ex.Message
            });
        }
    }

    /// <summary>
    /// Выход: отзывает refresh-токен и удаляет cookie. Повторный вызов безопасен.
    /// </summary>
    [HttpPost("logout")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout()
    {
        await authService.Logout(Request.Cookies[RefreshCookieName]);
        DeleteRefreshCookie();
        return NoContent();
    }

    /// <summary>
    /// Текущий сотрудник по access-токену. Без токена или с недействительным токеном — 401.
    /// </summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public ActionResult<UserDto> Me()
    {
        var id = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (!Guid.TryParse(id, out var employeeId))
            return Unauthorized();

        return Ok(new UserDto(
            employeeId,
            User.FindFirst(JwtTokenService.LoginClaim)?.Value ?? string.Empty,
            User.FindFirst(JwtTokenService.NameClaim)?.Value ?? string.Empty,
            User.FindFirst(JwtTokenService.RoleClaim)?.Value ?? string.Empty));
    }

    /// <summary>
    /// Ставит refresh-токен в httpOnly-cookie: JavaScript его не прочитает, а браузер отправит сам.
    /// </summary>
    private void SetRefreshCookie(string token, DateTime expiresAt) =>
        Response.Cookies.Append(RefreshCookieName, token, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = RefreshCookiePath,
            Expires = expiresAt
        });

    /// <summary>
    /// Удаляет refresh-cookie. Параметры должны совпадать с теми, с которыми её ставили.
    /// </summary>
    private void DeleteRefreshCookie() =>
        Response.Cookies.Delete(RefreshCookieName, new CookieOptions
        {
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = RefreshCookiePath
        });

    /// <summary>
    /// Ответ без refresh-токена — он остаётся только в cookie.
    /// </summary>
    private static AuthResponseDto ToResponse(AuthResultDto result) =>
        new(result.AccessToken, result.AccessTokenExpiresAt, result.User);
}
