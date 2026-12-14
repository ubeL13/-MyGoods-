using MyGoods.Core.Entities;

namespace MyGoods.Core.Repositories;

/// <summary>
/// Репозиторий refresh-токенов.
/// </summary>
public interface IRefreshTokenRepository
{
    /// <summary>
    /// Токен по хешу вместе с сотрудником или null.
    /// </summary>
    /// <param name="tokenHash">Хеш токена</param>
    Task<RefreshToken?> GetByHash(string tokenHash);

    /// <summary>
    /// Токен по идентификатору или null.
    /// </summary>
    /// <param name="id">Идентификатор токена</param>
    Task<RefreshToken?> GetById(Guid id);

    /// <summary>
    /// Сохраняет новый токен.
    /// </summary>
    /// <param name="token">Токен</param>
    Task Create(RefreshToken token);

    /// <summary>
    /// Сохраняет изменения токена (отзыв, ссылка на следующий).
    /// </summary>
    /// <param name="token">Токен</param>
    Task Update(RefreshToken token);

    /// <summary>
    /// Отзывает все действующие токены сотрудника: используется, когда пришёл уже отозванный токен.
    /// </summary>
    /// <param name="employeeId">Сотрудник</param>
    /// <param name="revokedAt">Когда отзывать (UTC)</param>
    Task RevokeAll(Guid employeeId, DateTime revokedAt);
}
