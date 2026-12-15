using MyGoods.Dto.Auth;

namespace MyGoods.Dto.Services;

/// <summary>
/// Вход сотрудников: проверка пароля, выдача и обновление токенов, выход.
/// </summary>
public interface IAuthService
{
    /// <summary>
    /// Вход по логину и паролю. Неверный логин, пароль или заблокированная учётная запись —
    /// одинаковый UnauthorizedException (401), чтобы нельзя было подобрать логины.
    /// </summary>
    /// <param name="dto">Логин и пароль</param>
    Task<AuthResultDto> Login(LoginDto dto);

    /// <summary>
    /// Обновляет access-токен по refresh-токену из cookie и выдаёт новый refresh (ротация).
    /// Нет токена, он просрочен, отозван или сотрудник заблокирован — 401.
    /// </summary>
    /// <param name="refreshToken">Refresh-токен из httpOnly-cookie</param>
    Task<AuthResultDto> Refresh(string? refreshToken);

    /// <summary>
    /// Выход: отзывает refresh-токен. Если токена нет или он уже недействителен — ничего не делает.
    /// </summary>
    /// <param name="refreshToken">Refresh-токен из httpOnly-cookie</param>
    Task Logout(string? refreshToken);
}
