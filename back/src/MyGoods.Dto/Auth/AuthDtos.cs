using System.ComponentModel.DataAnnotations;

namespace MyGoods.Dto.Auth;

/// <summary>
/// Вход по логину и паролю.
/// </summary>
public class LoginDto
{
    /// <summary>
    /// Логин (без учёта регистра).
    /// </summary>
    [Required(ErrorMessage = "Введите логин.")]
    [MaxLength(50, ErrorMessage = "Логин не длиннее 50 символов.")]
    public string Login { get; set; } = string.Empty;

    /// <summary>
    /// Пароль.
    /// </summary>
    [Required(ErrorMessage = "Введите пароль.")]
    [MaxLength(200, ErrorMessage = "Пароль не длиннее 200 символов.")]
    public string Password { get; set; } = string.Empty;
}

/// <summary>
/// Сотрудник в ответе API.
/// </summary>
/// <param name="Id">Идентификатор</param>
/// <param name="Login">Логин</param>
/// <param name="FullName">Имя и фамилия</param>
/// <param name="Role">Роль: Admin, Manager, Storekeeper</param>
public record UserDto(Guid Id, string Login, string FullName, string Role);

/// <summary>
/// Ответ на вход и обновление сессии. Refresh-токен в теле не приходит — он в httpOnly-cookie.
/// </summary>
/// <param name="AccessToken">Токен доступа (JWT) для заголовка Authorization: Bearer …</param>
/// <param name="AccessTokenExpiresAt">Когда токен перестанет действовать (UTC)</param>
/// <param name="User">Вошедший сотрудник</param>
public record AuthResponseDto(string AccessToken, DateTime AccessTokenExpiresAt, UserDto User);

/// <summary>
/// Результат входа для контроллера: ответ плюс refresh-токен, который кладётся в cookie и не попадает в JSON.
/// </summary>
/// <param name="AccessToken">Токен доступа (JWT)</param>
/// <param name="AccessTokenExpiresAt">Когда токен перестанет действовать (UTC)</param>
/// <param name="RefreshToken">Refresh-токен для httpOnly-cookie</param>
/// <param name="RefreshTokenExpiresAt">Когда refresh-токен перестанет действовать (UTC)</param>
/// <param name="User">Вошедший сотрудник</param>
public record AuthResultDto(
    string AccessToken,
    DateTime AccessTokenExpiresAt,
    string RefreshToken,
    DateTime RefreshTokenExpiresAt,
    UserDto User);
