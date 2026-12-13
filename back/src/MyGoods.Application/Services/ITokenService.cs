using MyGoods.Core.Entities;

namespace MyGoods.Application.Services;

/// <summary>
/// Выпуск токенов для вошедшего сотрудника. Реализация (JWT) — в Api, где подключена библиотека токенов.
/// </summary>
public interface ITokenService
{
    /// <summary>
    /// Создаёт подписанный access-токен с идентификатором, логином, именем и ролью сотрудника.
    /// </summary>
    /// <param name="employee">Сотрудник</param>
    /// <returns>Токен и момент, когда он перестанет действовать (UTC)</returns>
    (string Token, DateTime ExpiresAt) CreateToken(Employee employee);

    /// <summary>
    /// Создаёт случайный refresh-токен (секрет для httpOnly-cookie).
    /// </summary>
    string CreateRefreshToken();

    /// <summary>
    /// Хеш refresh-токена для хранения в базе: по нему можно найти сессию, но по хешу нельзя войти.
    /// </summary>
    /// <param name="refreshToken">Refresh-токен</param>
    string HashRefreshToken(string refreshToken);

    /// <summary>
    /// До какого момента будет действовать только что выданный refresh-токен (UTC).
    /// </summary>
    DateTime GetRefreshTokenExpiresAt();
}
