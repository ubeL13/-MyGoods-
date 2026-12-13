using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using MyGoods.Application.Services;
using MyGoods.Core.Entities;

namespace MyGoods.Api.Auth;

/// <summary>
/// Выпуск токенов: access-токен — JWT с подписью HMAC-SHA256, refresh-токен — случайная строка,
/// в базе хранится только её хеш.
/// </summary>
/// <param name="options">Настройки JWT</param>
public class JwtTokenService(JwtOptions options) : ITokenService
{
    /// <summary>
    /// Тип claim с ролью — тот же указан в проверке токена (Program.cs), чтобы работал [Authorize(Roles = …)].
    /// </summary>
    public const string RoleClaim = "role";

    /// <summary>
    /// Тип claim с именем сотрудника.
    /// </summary>
    public const string NameClaim = "name";

    /// <summary>
    /// Тип claim с логином сотрудника.
    /// </summary>
    public const string LoginClaim = "login";

    /// <inheritdoc />
    public (string Token, DateTime ExpiresAt) CreateToken(Employee employee)
    {
        var expiresAt = DateTime.UtcNow.AddMinutes(options.LifetimeMinutes);
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.SigningKey));

        var token = new JwtSecurityToken(
            issuer: options.Issuer,
            audience: options.Audience,
            claims:
            [
                new Claim(JwtRegisteredClaimNames.Sub, employee.Id.ToString()),
                new Claim(LoginClaim, employee.Login),
                new Claim(NameClaim, employee.FullName),
                new Claim(RoleClaim, employee.Role.ToString())
            ],
            expires: expiresAt,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }

    /// <inheritdoc />
    public string CreateRefreshToken() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');

    /// <inheritdoc />
    public string HashRefreshToken(string refreshToken) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)));

    /// <inheritdoc />
    public DateTime GetRefreshTokenExpiresAt() =>
        DateTime.UtcNow.AddDays(options.RefreshLifetimeDays);
}
