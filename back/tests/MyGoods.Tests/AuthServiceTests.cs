using MyGoods.Application.Exceptions;
using MyGoods.Application.Helpers;
using MyGoods.Application.Services;
using MyGoods.Core.Entities;
using MyGoods.Core.Enums;
using MyGoods.Dto.Auth;
using MyGoods.Tests.Fakes;

namespace MyGoods.Tests;

/// <summary>
/// Тесты входа: проверка пароля по хешу, одинаковый ответ на любые неверные данные,
/// выдача и ротация refresh-токена, выход, заблокированный сотрудник.
/// </summary>
public class AuthServiceTests
{
    private const string Password = "Secret-2026";

    private readonly FakeEmployeeRepository _employees = new();
    private readonly FakeTokenService _tokens = new();
    private readonly AuthService _service;
    private readonly Employee _storekeeper;

    /// <summary>
    /// Заглушка выпуска токенов: access-токен с логином, refresh — со сквозным номером,
    /// чтобы было видно ротацию (старый перестаёт находиться).
    /// </summary>
    private sealed class FakeTokenService : ITokenService
    {
        private int _refreshCounter;

        public (string Token, DateTime ExpiresAt) CreateToken(Employee employee) =>
            ($"token-for-{employee.Login}", new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc));

        public string CreateRefreshToken() => $"refresh-{++_refreshCounter}";

        public string HashRefreshToken(string refreshToken) => $"hash:{refreshToken}";

        public DateTime GetRefreshTokenExpiresAt() => new DateTime(2026, 12, 20, 0, 0, 0, DateTimeKind.Utc);
    }

    /// <summary>
    /// Перед каждым тестом: активный кладовщик с паролем, сохранённым как хеш.
    /// </summary>
    public AuthServiceTests()
    {
        _storekeeper = new Employee
        {
            Id = Guid.NewGuid(),
            Login = "petrov",
            FullName = "Пётр Петров",
            Role = EmployeeRole.Storekeeper
        };
        _storekeeper.PasswordHash = PasswordHelper.Hash(_storekeeper, Password);
        _employees.Employees.Add(_storekeeper);

        _service = new AuthService(_employees, _tokens);
    }

    private static LoginDto Credentials(string login, string password) => new() { Login = login, Password = password };

    // ---------- Вход ----------

    /// <summary>
    /// Верные логин (в любом регистре) и пароль — access-токен, данные сотрудника
    /// и refresh-токен, хеш которого сохранён в учётной записи.
    /// </summary>
    [Fact]
    public async Task Login_ValidCredentials_ReturnsTokensAndStoresRefreshHash()
    {
        var result = await _service.Login(Credentials(" Petrov ", Password));

        Assert.Equal("token-for-petrov", result.AccessToken);
        Assert.Equal(new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc), result.AccessTokenExpiresAt);
        Assert.Equal("petrov", result.User.Login);
        Assert.Equal("Пётр Петров", result.User.FullName);
        Assert.Equal("Storekeeper", result.User.Role);

        Assert.Equal("refresh-1", result.RefreshToken);
        Assert.Equal("hash:refresh-1", _storekeeper.RefreshTokenHash);
        Assert.Equal(new DateTime(2026, 12, 20, 0, 0, 0, DateTimeKind.Utc), _storekeeper.RefreshTokenExpiresAt);
    }

    /// <summary>
    /// Неверный пароль и несуществующий логин дают одинаковую ошибку — по ответу нельзя узнать, есть ли такой логин.
    /// </summary>
    [Fact]
    public async Task Login_WrongPasswordOrUnknownLogin_SameUnauthorized()
    {
        var wrongPassword = await Assert.ThrowsAsync<UnauthorizedException>(() => _service.Login(Credentials("petrov", "wrong")));
        var unknownLogin = await Assert.ThrowsAsync<UnauthorizedException>(() => _service.Login(Credentials("nobody", Password)));

        Assert.Equal(wrongPassword.Message, unknownLogin.Message);
    }

    /// <summary>
    /// Заблокированный сотрудник не может войти даже с верным паролем.
    /// </summary>
    [Fact]
    public async Task Login_Blocked_ThrowsUnauthorized()
    {
        _storekeeper.IsActive = false;

        await Assert.ThrowsAsync<UnauthorizedException>(() => _service.Login(Credentials("petrov", Password)));
    }

    /// <summary>
    /// Повторный вход выдаёт новый refresh-токен, старый перестаёт действовать.
    /// </summary>
    [Fact]
    public async Task Login_SecondTime_RotatesRefreshToken()
    {
        await _service.Login(Credentials("petrov", Password));
        var second = await _service.Login(Credentials("petrov", Password));

        Assert.Equal("refresh-2", second.RefreshToken);
        await Assert.ThrowsAsync<UnauthorizedException>(() => _service.Refresh("refresh-1"));
    }

    // ---------- Обновление ----------

    /// <summary>
    /// Верный refresh-токен даёт новый access и новый refresh; использованный старый больше не работает.
    /// </summary>
    [Fact]
    public async Task Refresh_Valid_RotatesAndReturnsNewAccessToken()
    {
        await _service.Login(Credentials("petrov", Password));

        var result = await _service.Refresh("refresh-1");

        Assert.Equal("token-for-petrov", result.AccessToken);
        Assert.Equal("refresh-2", result.RefreshToken);
        Assert.Equal("hash:refresh-2", _storekeeper.RefreshTokenHash);
        await Assert.ThrowsAsync<UnauthorizedException>(() => _service.Refresh("refresh-1"));
    }

    /// <summary>
    /// Просроченный, неизвестный или пустой refresh-токен — UnauthorizedException с одинаковым текстом.
    /// </summary>
    [Fact]
    public async Task Refresh_ExpiredUnknownOrEmpty_ThrowsUnauthorized()
    {
        await _service.Login(Credentials("petrov", Password));
        _storekeeper.RefreshTokenExpiresAt = DateTime.UtcNow.AddMinutes(-1);

        var expired = await Assert.ThrowsAsync<UnauthorizedException>(() => _service.Refresh("refresh-1"));
        var unknown = await Assert.ThrowsAsync<UnauthorizedException>(() => _service.Refresh("unknown"));
        var empty = await Assert.ThrowsAsync<UnauthorizedException>(() => _service.Refresh(null));

        Assert.Equal(expired.Message, unknown.Message);
        Assert.Equal(expired.Message, empty.Message);
    }

    /// <summary>
    /// Заблокированному сотруднику refresh не выдаётся, даже если токен ещё не просрочен.
    /// </summary>
    [Fact]
    public async Task Refresh_BlockedEmployee_ThrowsUnauthorized()
    {
        await _service.Login(Credentials("petrov", Password));
        _storekeeper.IsActive = false;

        await Assert.ThrowsAsync<UnauthorizedException>(() => _service.Refresh("refresh-1"));
    }

    // ---------- Выход ----------

    /// <summary>
    /// Выход отзывает refresh-токен: после него сессию не обновить.
    /// </summary>
    [Fact]
    public async Task Logout_RevokesSession()
    {
        await _service.Login(Credentials("petrov", Password));

        await _service.Logout("refresh-1");

        Assert.Null(_storekeeper.RefreshTokenHash);
        Assert.Null(_storekeeper.RefreshTokenExpiresAt);
        await Assert.ThrowsAsync<UnauthorizedException>(() => _service.Refresh("refresh-1"));
    }

    /// <summary>
    /// Выход без cookie (или с чужим токеном) не падает — просто нечего отзывать.
    /// </summary>
    [Fact]
    public async Task Logout_WithoutValidToken_DoesNothing()
    {
        await _service.Login(Credentials("petrov", Password));

        await _service.Logout(null);
        await _service.Logout("unknown");

        Assert.NotNull(_storekeeper.RefreshTokenHash);
    }

    // ---------- Хранение пароля ----------

    /// <summary>
    /// Пароль хранится только хешем: в хеше нет пароля, одинаковые пароли дают разные хеши (соль).
    /// </summary>
    [Fact]
    public void PasswordHash_IsSaltedAndDoesNotContainPassword()
    {
        var other = new Employee { Login = "ivanova", FullName = "Анна Иванова", Role = EmployeeRole.Manager };
        var otherHash = PasswordHelper.Hash(other, Password);

        Assert.DoesNotContain(Password, _storekeeper.PasswordHash);
        Assert.NotEqual(_storekeeper.PasswordHash, otherHash);
        Assert.True(PasswordHelper.Verify(_storekeeper, Password));
        Assert.False(PasswordHelper.Verify(_storekeeper, Password + "!"));
    }
}
