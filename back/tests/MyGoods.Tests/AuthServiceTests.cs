using MyGoods.Application.Exceptions;
using MyGoods.Application.Helpers;
using MyGoods.Application.Services;
using MyGoods.Core.Entities;
using MyGoods.Core.Enums;
using MyGoods.Dto.Auth;
using MyGoods.Tests.Fakes;

namespace MyGoods.Tests;

/// <summary>
/// Тесты входа: проверка пароля, блокировка после неудачных попыток, выдача и ротация refresh-токенов,
/// отзыв цепочки при повторном использовании, выход.
/// </summary>
public class AuthServiceTests
{
    private const string Password = "Secret-2026";

    private readonly FakeEmployeeRepository _employees = new();
    private readonly FakeRefreshTokenRepository _refreshTokens;
    private readonly FakeTokenService _tokens = new();
    private readonly AuthService _service;
    private readonly Employee _storekeeper;

    /// <summary>
    /// Заглушка выпуска токенов: access — с логином, refresh — со сквозным номером,
    /// чтобы была видна ротация цепочки.
    /// </summary>
    private sealed class FakeTokenService : ITokenService
    {
        private int _refreshCounter;

        public (string Token, DateTime ExpiresAt) CreateToken(Employee employee) =>
            ($"token-for-{employee.Login}", new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc));

        public string CreateRefreshToken() => $"refresh-{++_refreshCounter}";

        public string HashRefreshToken(string refreshToken) => $"hash:{refreshToken}";

        public DateTime GetRefreshTokenExpiresAt() => DateTime.UtcNow.AddDays(7);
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

        _refreshTokens = new FakeRefreshTokenRepository(_employees);
        _service = new AuthService(_employees, _refreshTokens, _tokens);
    }

    private static LoginDto Credentials(string login, string password) => new() { Login = login, Password = password };

    // ---------- Вход ----------

    /// <summary>
    /// Верные логин (в любом регистре) и пароль — access-токен, данные сотрудника
    /// и refresh-токен, хеш которого сохранён в цепочке.
    /// </summary>
    [Fact]
    public async Task Login_ValidCredentials_ReturnsTokensAndStoresRefreshHash()
    {
        var result = await _service.Login(Credentials(" Petrov ", Password));

        Assert.Equal("token-for-petrov", result.AccessToken);
        Assert.Equal("petrov", result.User.Login);
        Assert.Equal("Storekeeper", result.User.Role);
        Assert.Equal("refresh-1", result.RefreshToken);

        var token = Assert.Single(_refreshTokens.Tokens);
        Assert.Equal("hash:refresh-1", token.TokenHash);
        Assert.Equal(_storekeeper.Id, token.EmployeeId);
        Assert.Null(token.RevokedAt);
        Assert.Equal(0, _storekeeper.FailedLoginCount);
    }

    /// <summary>
    /// Неверный пароль и несуществующий логин дают одинаковую ошибку — нельзя узнать, есть ли такой логин.
    /// </summary>
    [Fact]
    public async Task Login_WrongPasswordOrUnknownLogin_SameUnauthorized()
    {
        var wrongPassword = await Assert.ThrowsAsync<UnauthorizedException>(() => _service.Login(Credentials("petrov", "wrong")));
        var unknownLogin = await Assert.ThrowsAsync<UnauthorizedException>(() => _service.Login(Credentials("nobody", Password)));

        Assert.Equal(wrongPassword.Message, unknownLogin.Message);
        Assert.Equal("Неверный логин или пароль.", wrongPassword.Message);
    }

    /// <summary>
    /// Заблокированный сотрудник не может войти даже с верным паролем.
    /// </summary>
    [Fact]
    public async Task Login_Blocked_ThrowsUnauthorized()
    {
        _storekeeper.IsActive = false;

        await Assert.ThrowsAsync<UnauthorizedException>(() => _service.Login(Credentials("petrov", Password)));
        Assert.Equal(0, _storekeeper.FailedLoginCount);
    }

    /// <summary>
    /// Пять неудачных попыток подряд блокируют вход на 5 минут; пока блокировка идёт — 429 даже с верным паролем.
    /// </summary>
    [Fact]
    public async Task Login_FiveFailures_LockoutThenTooManyRequests()
    {
        for (var i = 0; i < 4; i++)
            await Assert.ThrowsAsync<UnauthorizedException>(() => _service.Login(Credentials("petrov", "wrong")));

        Assert.Equal(4, _storekeeper.FailedLoginCount);

        await Assert.ThrowsAsync<TooManyRequestsException>(() => _service.Login(Credentials("petrov", "wrong")));
        Assert.NotNull(_storekeeper.LockoutUntil);
        Assert.True(_storekeeper.LockoutUntil > DateTime.UtcNow);

        await Assert.ThrowsAsync<TooManyRequestsException>(() => _service.Login(Credentials("petrov", Password)));
    }

    /// <summary>
    /// Успешный вход обнуляет счётчик неудач и снимает блокировку, которая уже истекла.
    /// </summary>
    [Fact]
    public async Task Login_Success_ResetsFailedAttempts()
    {
        _storekeeper.FailedLoginCount = 3;
        _storekeeper.LockoutUntil = DateTime.UtcNow.AddMinutes(-1);

        await _service.Login(Credentials("petrov", Password));

        Assert.Equal(0, _storekeeper.FailedLoginCount);
        Assert.Null(_storekeeper.LockoutUntil);
    }

    // ---------- Обновление ----------

    /// <summary>
    /// Верный refresh-токен даёт новый access и новый refresh; старый отзывается и ссылается на новый.
    /// </summary>
    [Fact]
    public async Task Refresh_Valid_RotatesChain()
    {
        await _service.Login(Credentials("petrov", Password));

        var result = await _service.Refresh("refresh-1");

        Assert.Equal("refresh-2", result.RefreshToken);
        var old = _refreshTokens.Tokens.Single(t => t.TokenHash == "hash:refresh-1");
        var fresh = _refreshTokens.Tokens.Single(t => t.TokenHash == "hash:refresh-2");

        Assert.NotNull(old.RevokedAt);
        Assert.Equal(fresh.Id, old.ReplacedByTokenId);
        Assert.Null(fresh.RevokedAt);
    }

    /// <summary>
    /// Повторный запрос со старым токеном в течение 30 секунд — это вкладка, а не кража: сессия продолжается,
    /// а новый токен продолжает цепочку (текущий отзывается и ссылается на новый).
    /// </summary>
    [Fact]
    public async Task Refresh_ReusedWithinGrace_IssuesNewToken()
    {
        await _service.Login(Credentials("petrov", Password));
        await _service.Refresh("refresh-1");

        var result = await _service.Refresh("refresh-1");

        Assert.Equal("refresh-3", result.RefreshToken);

        var second = _refreshTokens.Tokens.Single(t => t.TokenHash == "hash:refresh-2");
        var third = _refreshTokens.Tokens.Single(t => t.TokenHash == "hash:refresh-3");
        Assert.NotNull(second.RevokedAt);
        Assert.Equal(third.Id, second.ReplacedByTokenId);
    }

    /// <summary>
    /// После выхода старый refresh-токен в 30-секундном окне не должен выдавать новую сессию.
    /// </summary>
    [Fact]
    public async Task Refresh_ReusedAfterLogoutWithinGrace_ThrowsUnauthorized()
    {
        await _service.Login(Credentials("petrov", Password));
        await _service.Refresh("refresh-1"); // refresh-1 отозван, цепочка ведёт на refresh-2
        await _service.Logout("refresh-2"); // выход отзывает последний токен цепочки

        await Assert.ThrowsAsync<UnauthorizedException>(() => _service.Refresh("refresh-1"));
    }

    /// <summary>
    /// Повторное использование старого токена позже 30 секунд отзывает всю цепочку сотрудника.
    /// </summary>
    [Fact]
    public async Task Refresh_ReusedAfterGrace_RevokesWholeChain()
    {
        await _service.Login(Credentials("petrov", Password));
        await _service.Refresh("refresh-1");

        var old = _refreshTokens.Tokens.Single(t => t.TokenHash == "hash:refresh-1");
        old.RevokedAt = DateTime.UtcNow.AddSeconds(-31);

        await Assert.ThrowsAsync<UnauthorizedException>(() => _service.Refresh("refresh-1"));
        await Assert.ThrowsAsync<UnauthorizedException>(() => _service.Refresh("refresh-2"));
    }

    /// <summary>
    /// Просроченный, неизвестный или пустой refresh-токен — UnauthorizedException с одинаковым текстом.
    /// </summary>
    [Fact]
    public async Task Refresh_ExpiredUnknownOrEmpty_ThrowsUnauthorized()
    {
        await _service.Login(Credentials("petrov", Password));
        _refreshTokens.Tokens.Single().ExpiresAt = DateTime.UtcNow.AddMinutes(-1);

        var expired = await Assert.ThrowsAsync<UnauthorizedException>(() => _service.Refresh("refresh-1"));
        var unknown = await Assert.ThrowsAsync<UnauthorizedException>(() => _service.Refresh("unknown"));
        var empty = await Assert.ThrowsAsync<UnauthorizedException>(() => _service.Refresh(null));

        Assert.Equal("Сессия истекла. Войдите снова.", expired.Message);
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

        Assert.NotNull(_refreshTokens.Tokens.Single().RevokedAt);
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

        Assert.Null(_refreshTokens.Tokens.Single().RevokedAt);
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
