using Microsoft.Extensions.Logging;
using MyGoods.Application.Exceptions;
using MyGoods.Application.Helpers;
using MyGoods.Core.Entities;
using MyGoods.Core.Repositories;
using MyGoods.Dto.Auth;
using MyGoods.Dto.Services;

namespace MyGoods.Application.Services;

/// <summary>
/// Вход сотрудников: проверка пароля по хешу, блокировка после неудачных попыток,
/// выдача access- и refresh-токенов, обновление цепочки и выход.
/// </summary>
/// <param name="employeeRepository">Репозиторий сотрудников</param>
/// <param name="refreshTokenRepository">Репозиторий refresh-токенов</param>
/// <param name="tokenService">Выпуск токенов</param>
/// <param name="logger">Логгер для журнала безопасности (в тестах не нужен)</param>
public class AuthService(
    IEmployeeRepository employeeRepository,
    IRefreshTokenRepository refreshTokenRepository,
    ITokenService tokenService,
    ILogger<AuthService>? logger = null) : IAuthService
{
    /// <summary>
    /// Один и тот же ответ на неверный логин и пароль — не подсказываем, что именно не так.
    /// </summary>
    private const string LoginFailed = "Неверный логин или пароль.";

    /// <summary>
    /// Один и тот же ответ на любую проблему с refresh-токеном.
    /// </summary>
    private const string SessionExpired = "Сессия истекла. Войдите снова.";

    /// <summary>
    /// Ответ, когда вход временно заблокирован после неудачных попыток.
    /// </summary>
    private const string LockedOut = "Слишком много неудачных попыток входа. Попробуйте через несколько минут.";

    /// <summary>
    /// Сколько неудачных попыток подряд блокируют вход.
    /// </summary>
    private const int MaxFailedAttempts = 5;

    /// <summary>
    /// На сколько блокируется вход.
    /// </summary>
    private static readonly TimeSpan LockoutTime = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Окно, в котором повторный запрос со старым refresh-токеном считается не кражей,
    /// а одновременным запросом из другой вкладки.
    /// </summary>
    private static readonly TimeSpan ReuseGrace = TimeSpan.FromSeconds(30);

    /// <inheritdoc />
    public async Task<AuthResultDto> Login(LoginDto dto)
    {
        var employee = await employeeRepository.GetByLogin(dto.Login);
        if (employee == null)
            throw new UnauthorizedException(LoginFailed);

        var now = DateTime.UtcNow;
        if (employee.LockoutUntil > now)
            throw new TooManyRequestsException(LockedOut);

        if (!employee.IsActive)
            throw new UnauthorizedException(LoginFailed);

        if (!PasswordHelper.Verify(employee, dto.Password))
            await RegisterFailedAttempt(employee, now);

        // Успешный вход обнуляет счётчик неудач
        if (employee.FailedLoginCount != 0 || employee.LockoutUntil != null)
        {
            employee.FailedLoginCount = 0;
            employee.LockoutUntil = null;
            employee.UpdatedAt = now;
            await employeeRepository.Update(employee);
        }

        return await IssueTokens(employee, now);
    }

    /// <inheritdoc />
    public async Task<AuthResultDto> Refresh(string? refreshToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
            throw new UnauthorizedException(SessionExpired);

        var token = await refreshTokenRepository.GetByHash(tokenService.HashRefreshToken(refreshToken));
        var now = DateTime.UtcNow;

        if (token?.Employee == null || !token.Employee.IsActive || token.ExpiresAt <= now)
            throw new UnauthorizedException(SessionExpired);

        if (token.RevokedAt != null)
        {
            // В течение 30 секунд после ротации старый токен мог прийти из другой вкладки — это не кража.
            // Новый токен продолжает цепочку: текущий токен тоже отзывается и ссылается на новый
            if (token.ReplacedByTokenId != null && now - token.RevokedAt.Value <= ReuseGrace)
            {
                var current = await GetLastInChain(token);

                // Последний токен цепочки отозван — был выход или отзыв всех сессий, продолжать нечего
                if (current is not { RevokedAt: null })
                    throw new UnauthorizedException(SessionExpired);

                return await IssueTokens(token.Employee, now, current);
            }

            // Старый токен использован повторно — возможно, его украли: отзываем все сессии сотрудника
            await refreshTokenRepository.RevokeAll(token.EmployeeId, now);
            logger?.LogWarning(
                "Security {Event}: employee={EmployeeId} — старый refresh-токен использован повторно, все сессии сотрудника отозваны",
                "refresh_reuse_detected", token.EmployeeId);
            throw new UnauthorizedException(SessionExpired);
        }

        return await IssueTokens(token.Employee, now, token);
    }

    /// <inheritdoc />
    public async Task Logout(string? refreshToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
            return;

        var token = await refreshTokenRepository.GetByHash(tokenService.HashRefreshToken(refreshToken));
        if (token == null || token.RevokedAt != null)
            return;

        token.RevokedAt = DateTime.UtcNow;
        await refreshTokenRepository.Update(token);
    }

    /// <summary>
    /// Находит последний токен цепочки: идёт по ссылкам на замену, пока они есть.
    /// </summary>
    /// <param name="token">Токен, с которого начинается поиск</param>
    private async Task<RefreshToken?> GetLastInChain(RefreshToken token)
    {
        var current = token;
        while (current?.ReplacedByTokenId != null)
            current = await refreshTokenRepository.GetById(current.ReplacedByTokenId.Value);

        return current;
    }

    /// <summary>
    /// Считает неудачную попытку входа: на пятой подряд блокирует вход на 5 минут.
    /// </summary>
    /// <param name="employee">Сотрудник</param>
    /// <param name="now">Текущий момент (UTC)</param>
    private async Task RegisterFailedAttempt(Employee employee, DateTime now)
    {
        employee.FailedLoginCount++;
        employee.UpdatedAt = now;

        if (employee.FailedLoginCount >= MaxFailedAttempts)
        {
            employee.LockoutUntil = now.Add(LockoutTime);
            employee.FailedLoginCount = 0;
            await employeeRepository.Update(employee);
            throw new TooManyRequestsException(LockedOut);
        }

        await employeeRepository.Update(employee);
        throw new UnauthorizedException(LoginFailed);
    }

    /// <summary>
    /// Выдаёт пару токенов. Если передан текущий refresh-токен, старый отзывается и ссылается на новый.
    /// </summary>
    /// <param name="employee">Сотрудник</param>
    /// <param name="now">Текущий момент (UTC)</param>
    /// <param name="previous">Текущий refresh-токен при ротации</param>
    private async Task<AuthResultDto> IssueTokens(Employee employee, DateTime now, RefreshToken? previous = null)
    {
        var (accessToken, accessExpiresAt) = tokenService.CreateToken(employee);
        var refreshToken = tokenService.CreateRefreshToken();
        var refreshExpiresAt = tokenService.GetRefreshTokenExpiresAt();

        var token = new RefreshToken
        {
            Id = Guid.NewGuid(),
            EmployeeId = employee.Id,
            TokenHash = tokenService.HashRefreshToken(refreshToken),
            ExpiresAt = refreshExpiresAt,
            CreatedAt = now
        };

        await refreshTokenRepository.Create(token);

        if (previous != null)
        {
            previous.RevokedAt = now;
            previous.ReplacedByTokenId = token.Id;
            await refreshTokenRepository.Update(previous);
        }

        return new AuthResultDto(
            accessToken,
            accessExpiresAt,
            refreshToken,
            refreshExpiresAt,
            new UserDto(employee.Id, employee.Login, employee.FullName, employee.Role.ToString()));
    }
}
