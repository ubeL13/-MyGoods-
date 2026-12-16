using System.ComponentModel.DataAnnotations;

namespace MyGoods.Dto.Employees;

/// <summary>
/// Создание сотрудника администратором.
/// </summary>
public class EmployeeCreateDto
{
    /// <summary>
    /// Логин: латинские буквы, цифры, точка, дефис, подчёркивание (регистр не важен).
    /// </summary>
    [Required(ErrorMessage = "Укажите логин.")]
    [RegularExpression(@"^\s*[A-Za-z0-9._-]{3,50}\s*$", ErrorMessage = "Логин — от 3 до 50 символов: латинские буквы, цифры, точка, дефис, подчёркивание.")]
    public string Login { get; set; } = string.Empty;

    /// <summary>
    /// Имя и фамилия.
    /// </summary>
    [Required(ErrorMessage = "Укажите имя сотрудника.")]
    [MaxLength(200, ErrorMessage = "Имя не длиннее 200 символов.")]
    public string FullName { get; set; } = string.Empty;

    /// <summary>
    /// Роль: Admin, Manager, Storekeeper.
    /// </summary>
    [Required(ErrorMessage = "Укажите роль.")]
    [AllowedValues("Admin", "Manager", "Storekeeper", ErrorMessage = "role: допустимо Admin, Manager, Storekeeper.")]
    public string Role { get; set; } = string.Empty;

    /// <summary>
    /// Пароль (не короче 8 символов). Хранится только хешем.
    /// </summary>
    [Required(ErrorMessage = "Укажите пароль.")]
    [StringLength(200, MinimumLength = 8, ErrorMessage = "Пароль — от 8 до 200 символов.")]
    public string Password { get; set; } = string.Empty;
}

/// <summary>
/// Изменение имени и роли сотрудника.
/// </summary>
public class EmployeeEditDto
{
    /// <summary>
    /// Имя и фамилия.
    /// </summary>
    [Required(ErrorMessage = "Укажите имя сотрудника.")]
    [MaxLength(200, ErrorMessage = "Имя не длиннее 200 символов.")]
    public string FullName { get; set; } = string.Empty;

    /// <summary>
    /// Роль: Admin, Manager, Storekeeper.
    /// </summary>
    [Required(ErrorMessage = "Укажите роль.")]
    [AllowedValues("Admin", "Manager", "Storekeeper", ErrorMessage = "role: допустимо Admin, Manager, Storekeeper.")]
    public string Role { get; set; } = string.Empty;
}

/// <summary>
/// Блокировка или разблокировка сотрудника.
/// </summary>
public class EmployeeActiveDto
{
    /// <summary>
    /// False — заблокировать (войти нельзя), true — разблокировать.
    /// </summary>
    [Required(ErrorMessage = "Поле isActive обязательно.")]
    public bool? IsActive { get; set; }
}

/// <summary>
/// Новый пароль сотрудника (задаёт администратор).
/// </summary>
public class EmployeePasswordDto
{
    /// <summary>
    /// Пароль (не короче 8 символов).
    /// </summary>
    [Required(ErrorMessage = "Укажите пароль.")]
    [StringLength(200, MinimumLength = 8, ErrorMessage = "Пароль — от 8 до 200 символов.")]
    public string Password { get; set; } = string.Empty;
}

/// <summary>
/// Параметры списка сотрудников (строка запроса GET /api/v1/employees).
/// </summary>
public class EmployeeQueryDto
{
    /// <summary>
    /// Поиск по логину или имени.
    /// </summary>
    [MaxLength(200, ErrorMessage = "Поисковый запрос не длиннее 200 символов.")]
    public string? Search { get; set; }

    /// <summary>
    /// Роль: Admin, Manager, Storekeeper.
    /// </summary>
    [AllowedValues(null, "Admin", "Manager", "Storekeeper", ErrorMessage = "role: допустимо Admin, Manager, Storekeeper.")]
    public string? Role { get; set; }

    /// <summary>
    /// True — только активные, false — только заблокированные, не указано — все.
    /// </summary>
    public bool? IsActive { get; set; }

    /// <summary>
    /// Номер страницы, начиная с 1.
    /// </summary>
    [Range(1, int.MaxValue, ErrorMessage = "Номер страницы — от 1.")]
    public int Page { get; set; } = 1;

    /// <summary>
    /// Сотрудников на странице (1–100, по умолчанию 20).
    /// </summary>
    [Range(1, 100, ErrorMessage = "На странице от 1 до 100 сотрудников.")]
    public int Limit { get; set; } = 20;
}

/// <summary>
/// Сотрудник в ответе API. Хеш пароля никогда не возвращается.
/// </summary>
/// <param name="Id">Идентификатор</param>
/// <param name="Login">Логин</param>
/// <param name="FullName">Имя</param>
/// <param name="Role">Роль: Admin, Manager, Storekeeper</param>
/// <param name="IsActive">Активен (false — заблокирован)</param>
/// <param name="CreatedAt">Дата создания (UTC)</param>
/// <param name="UpdatedAt">Дата изменения (UTC)</param>
public record EmployeeDto(
    Guid Id,
    string Login,
    string FullName,
    string Role,
    bool IsActive,
    DateTime CreatedAt,
    DateTime UpdatedAt);
