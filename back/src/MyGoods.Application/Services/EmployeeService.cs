using MyGoods.Application.Exceptions;
using MyGoods.Application.Helpers;
using MyGoods.Core.Entities;
using MyGoods.Core.Enums;
using MyGoods.Core.Repositories;
using MyGoods.Dto;
using MyGoods.Dto.Employees;
using MyGoods.Dto.Services;

namespace MyGoods.Application.Services;

/// <summary>
/// Управление сотрудниками: создание, роли, блокировка, сброс пароля.
/// </summary>
/// <param name="employeeRepository">Репозиторий сотрудников</param>
/// <param name="refreshTokenRepository">Репозиторий refresh-токенов</param>
public class EmployeeService(IEmployeeRepository employeeRepository, IRefreshTokenRepository refreshTokenRepository) : IEmployeeService
{
    /// <inheritdoc />
    public async Task<PagedResult<EmployeeDto>> GetList(EmployeeQueryDto query)
    {
        EmployeeRole? role = query.Role == null ? null : Enum.Parse<EmployeeRole>(query.Role);
        var (items, total) = await employeeRepository.Search(query.Search, role, query.IsActive, query.Page, query.Limit);

        var totalPages = (int)Math.Ceiling(total / (double)query.Limit);
        return new PagedResult<EmployeeDto>(
            items.Select(MapperHelper.ToDto).ToList(),
            new PageMeta(query.Page, query.Limit, total, totalPages));
    }

    /// <inheritdoc />
    public async Task<EmployeeDto> GetById(Guid id) =>
        MapperHelper.ToDto(await GetEmployee(id));

    /// <inheritdoc />
    public async Task<EmployeeDto> Create(EmployeeCreateDto dto)
    {
        var login = dto.Login.Trim().ToLowerInvariant();
        if (await employeeRepository.GetByLogin(login) != null)
            throw new ConflictException($"Логин «{login}» уже занят.");

        var now = DateTime.UtcNow;
        var employee = new Employee
        {
            Login = login,
            FullName = dto.FullName.Trim(),
            Role = Enum.Parse<EmployeeRole>(dto.Role),
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        };
        employee.PasswordHash = PasswordHelper.Hash(employee, dto.Password);

        await employeeRepository.Create(employee);
        return MapperHelper.ToDto(employee);
    }

    /// <inheritdoc />
    public async Task<EmployeeDto> Update(Guid id, EmployeeEditDto dto)
    {
        var employee = await GetEmployee(id);
        var newRole = Enum.Parse<EmployeeRole>(dto.Role);

        if (employee.Role == EmployeeRole.Admin && newRole != EmployeeRole.Admin)
            await EnsureNotLastAdmin(employee);

        employee.FullName = dto.FullName.Trim();
        employee.Role = newRole;
        employee.UpdatedAt = DateTime.UtcNow;

        await employeeRepository.Update(employee);
        return MapperHelper.ToDto(employee);
    }

    /// <inheritdoc />
    public async Task<EmployeeDto> SetActive(Guid id, bool isActive, Guid currentEmployeeId)
    {
        var employee = await GetEmployee(id);

        if (!isActive)
        {
            if (employee.Id == currentEmployeeId)
                throw new ConflictException("Нельзя заблокировать самого себя.");

            if (employee.Role == EmployeeRole.Admin)
                await EnsureNotLastAdmin(employee);

            // После блокировки старые сессии не должны оживать при разблокировке
            await refreshTokenRepository.RevokeAll(employee.Id, DateTime.UtcNow);
        }

        employee.IsActive = isActive;
        employee.UpdatedAt = DateTime.UtcNow;

        await employeeRepository.Update(employee);
        return MapperHelper.ToDto(employee);
    }

    /// <inheritdoc />
    public async Task SetPassword(Guid id, EmployeePasswordDto dto)
    {
        var employee = await GetEmployee(id);

        employee.PasswordHash = PasswordHelper.Hash(employee, dto.Password);
        employee.FailedLoginCount = 0;
        employee.LockoutUntil = null;
        employee.UpdatedAt = DateTime.UtcNow;

        await employeeRepository.Update(employee);

        // Смена пароля должна завершать все старые сессии
        await refreshTokenRepository.RevokeAll(employee.Id, DateTime.UtcNow);
    }

    /// <summary>
    /// Без активного администратора управлять сотрудниками стало бы некому.
    /// </summary>
    /// <param name="admin">Администратор, которого блокируют или лишают роли</param>
    private async Task EnsureNotLastAdmin(Employee admin)
    {
        if (admin.IsActive && await employeeRepository.CountActiveAdmins() <= 1)
            throw new ConflictException("Это последний активный администратор — сначала назначьте другого.");
    }

    /// <summary>
    /// Находит сотрудника или бросает NotFoundException.
    /// </summary>
    /// <param name="id">Идентификатор сотрудника</param>
    private async Task<Employee> GetEmployee(Guid id) =>
        await employeeRepository.Read(id)
            ?? throw new NotFoundException($"Сотрудник с id {id} не найден.");
}
