using MyGoods.Dto.Employees;

namespace MyGoods.Dto.Services;

/// <summary>
/// Управление сотрудниками (администратор).
/// </summary>
public interface IEmployeeService
{
    /// <summary>
    /// Список сотрудников с поиском и фильтрами.
    /// </summary>
    /// <param name="query">Параметры списка</param>
    Task<PagedResult<EmployeeDto>> GetList(EmployeeQueryDto query);

    /// <summary>
    /// Сотрудник по идентификатору. Если нет — NotFoundException (404).
    /// </summary>
    /// <param name="id">Идентификатор сотрудника</param>
    Task<EmployeeDto> GetById(Guid id);

    /// <summary>
    /// Создаёт сотрудника. Логин занят (без учёта регистра) — ConflictException (409).
    /// </summary>
    /// <param name="dto">Логин, имя, роль, пароль</param>
    Task<EmployeeDto> Create(EmployeeCreateDto dto);

    /// <summary>
    /// Меняет имя и роль. Нельзя снять роль администратора с последнего активного администратора (409).
    /// </summary>
    /// <param name="id">Идентификатор сотрудника</param>
    /// <param name="dto">Имя и роль</param>
    Task<EmployeeDto> Update(Guid id, EmployeeEditDto dto);

    /// <summary>
    /// Блокирует или разблокирует. Нельзя заблокировать себя и последнего активного администратора (409).
    /// </summary>
    /// <param name="id">Идентификатор сотрудника</param>
    /// <param name="isActive">Новое состояние</param>
    /// <param name="currentEmployeeId">Кто выполняет действие</param>
    Task<EmployeeDto> SetActive(Guid id, bool isActive, Guid currentEmployeeId);

    /// <summary>
    /// Задаёт новый пароль сотруднику.
    /// </summary>
    /// <param name="id">Идентификатор сотрудника</param>
    /// <param name="dto">Новый пароль</param>
    Task SetPassword(Guid id, EmployeePasswordDto dto);
}
