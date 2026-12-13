using MyGoods.Application.Exceptions;
using MyGoods.Application.Helpers;
using MyGoods.Core.Entities;
using MyGoods.Core.Repositories;
using MyGoods.Dto.Auth;
using MyGoods.Dto.Services;

namespace MyGoods.Application.Services;

/// <summary>
/// Вход сотрудников: проверка пароля по хешу, выдача access- и refresh-токенов, обновление и выход.
/// </summary>
/// <param name="employeeRepository">Репозиторий сотрудников</param>
/// <param name="tokenService">Выпуск токенов</param>
public class AuthService(IEmployeeRepository employeeRepository, ITokenService tokenService) : IAuthService
{
    /// <summary>
    /// Один и тот же ответ на любую ошибку входа — не подсказываем, что именно не так.
    /// </summary>
    private const string LoginFailed = "Неверный логин или пароль.";

    /// <summary>
    /// Один и тот же ответ на любую проблему с refresh-токеном.
    /// </summary>
    private const string SessionExpired = "Сессия истекла — войдите заново.";

    /// <inheritdoc />
    public async Task<AuthResultDto> Login(LoginDto dto)
    {
        var employee = await employeeRepository.GetByLogin(dto.Login);

        if (employee == null || !PasswordHelper.Verify(employee, dto.Password) || !employee.IsActive)
            throw new UnauthorizedException(LoginFailed);

        return await IssueTokens(employee);
    }

    /// <inheritdoc />
    public async Task<AuthResultDto> Refresh(string? refreshToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
            throw new UnauthorizedException(SessionExpired);

        var employee = await employeeRepository.GetByRefreshTokenHash(
            tokenService.HashRefreshToken(refreshToken));

        // Просроченный, отозванный или заблокированный сотрудник — одинаковый ответ
        if (employee == null || !employee.IsActive || employee.RefreshTokenExpiresAt <= DateTime.UtcNow)
            throw new UnauthorizedException(SessionExpired);

        return await IssueTokens(employee);
    }

    /// <inheritdoc />
    public async Task Logout(string? refreshToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
            return;

        var employee = await employeeRepository.GetByRefreshTokenHash(
            tokenService.HashRefreshToken(refreshToken));

        if (employee == null)
            return;

        employee.RefreshTokenHash = null;
        employee.RefreshTokenExpiresAt = null;
        employee.UpdatedAt = DateTime.UtcNow;
        await employeeRepository.Update(employee);
    }

    /// <summary>
    /// Выдаёт пару токенов и сохраняет хеш refresh-токена в учётной записи.
    /// При каждом входе и обновлении сессии refresh-токен новый — старый перестаёт действовать.
    /// </summary>
    /// <param name="employee">Сотрудник</param>
    private async Task<AuthResultDto> IssueTokens(Employee employee)
    {
        var (accessToken, accessExpiresAt) = tokenService.CreateToken(employee);
        var refreshToken = tokenService.CreateRefreshToken();
        var refreshExpiresAt = tokenService.GetRefreshTokenExpiresAt();

        employee.RefreshTokenHash = tokenService.HashRefreshToken(refreshToken);
        employee.RefreshTokenExpiresAt = refreshExpiresAt;
        employee.UpdatedAt = DateTime.UtcNow;
        await employeeRepository.Update(employee);

        return new AuthResultDto(
            accessToken,
            accessExpiresAt,
            refreshToken,
            refreshExpiresAt,
            new UserDto(employee.Id, employee.Login, employee.FullName, employee.Role.ToString()));
    }
}
