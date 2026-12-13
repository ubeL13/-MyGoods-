namespace MyGoods.Api.Auth;

/// <summary>
/// Настройки JWT из секции «Jwt». Ключ подписи — секрет: задаётся через user-secrets или переменную окружения Jwt__Key.
/// </summary>
public class JwtOptions
{
    /// <summary>
    /// Минимальная длина ключа подписи в байтах для HMAC-SHA256.
    /// </summary>
    public const int MinKeyBytes = 32;

    /// <summary>
    /// Кто выпустил токен.
    /// </summary>
    public string Issuer { get; set; } = "MyGoods";

    /// <summary>
    /// Для кого токен.
    /// </summary>
    public string Audience { get; set; } = "MyGoods";

    /// <summary>
    /// Секретный ключ подписи (не меньше 32 байт).
    /// </summary>
    public string SigningKey { get; set; } = string.Empty;

    /// <summary>
    /// Сколько минут действует access-токен. Короткий срок — чтобы утёкший токен быстро переставал работать;
    /// сессию продолжает refresh-токен из cookie.
    /// </summary>
    public int LifetimeMinutes { get; set; } = 15;

    /// <summary>
    /// Сколько дней действует refresh-токен.
    /// </summary>
    public int RefreshLifetimeDays { get; set; } = 7;
}
