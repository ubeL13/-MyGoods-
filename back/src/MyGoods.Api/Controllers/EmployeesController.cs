using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyGoods.Dto;
using MyGoods.Dto.Employees;
using MyGoods.Dto.Services;

namespace MyGoods.Api.Controllers;

/// <summary>
/// Сотрудники и их роли. Доступно только администратору.
/// </summary>
/// <param name="employeeService">Сервис сотрудников</param>
[ApiController]
[Route("api/v1/employees")]
[Authorize(Roles = "Admin")]
public class EmployeesController(IEmployeeService employeeService) : ControllerBase
{
    /// <summary>
    /// Идентификатор вошедшего администратора — из токена.
    /// </summary>
    private Guid CurrentEmployeeId => Guid.Parse(User.FindFirst(JwtRegisteredClaimNames.Sub)!.Value);

    /// <summary>
    /// Список сотрудников: поиск по логину или имени, фильтр по роли и активности.
    /// </summary>
    /// <param name="query">Параметры списка из строки запроса</param>
    [HttpGet]
    [ProducesResponseType<PagedResult<EmployeeDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<EmployeeDto>>> GetList([FromQuery] EmployeeQueryDto query) =>
        Ok(await employeeService.GetList(query));

    /// <summary>
    /// Сотрудник по идентификатору.
    /// </summary>
    /// <param name="id">Идентификатор сотрудника</param>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<EmployeeDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EmployeeDto>> GetById(Guid id) =>
        Ok(await employeeService.GetById(id));

    /// <summary>
    /// Создаёт сотрудника с ролью и паролем. Логин занят — 409.
    /// </summary>
    /// <param name="dto">Логин, имя, роль, пароль</param>
    [HttpPost]
    [ProducesResponseType<EmployeeDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EmployeeDto>> Create(EmployeeCreateDto dto)
    {
        var employee = await employeeService.Create(dto);
        return Created($"/api/v1/employees/{employee.Id}", employee);
    }

    /// <summary>
    /// Меняет имя и роль. Снять роль с последнего активного администратора нельзя — 409.
    /// </summary>
    /// <param name="id">Идентификатор сотрудника</param>
    /// <param name="dto">Имя и роль</param>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<EmployeeDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EmployeeDto>> Update(Guid id, EmployeeEditDto dto) =>
        Ok(await employeeService.Update(id, dto));

    /// <summary>
    /// Блокирует или разблокирует. Заблокировать себя или последнего активного администратора нельзя — 409.
    /// </summary>
    /// <param name="id">Идентификатор сотрудника</param>
    /// <param name="dto">{"isActive": false}</param>
    [HttpPatch("{id:guid}/active")]
    [ProducesResponseType<EmployeeDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EmployeeDto>> SetActive(Guid id, EmployeeActiveDto dto) =>
        Ok(await employeeService.SetActive(id, dto.IsActive!.Value, CurrentEmployeeId));

    /// <summary>
    /// Задаёт сотруднику новый пароль.
    /// </summary>
    /// <param name="id">Идентификатор сотрудника</param>
    /// <param name="dto">Новый пароль</param>
    [HttpPost("{id:guid}/password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetPassword(Guid id, EmployeePasswordDto dto)
    {
        await employeeService.SetPassword(id, dto);
        return NoContent();
    }
}
