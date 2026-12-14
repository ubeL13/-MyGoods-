using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyGoods.Api.Auth;
using MyGoods.Dto;
using MyGoods.Dto.Inventories;
using MyGoods.Dto.Services;

namespace MyGoods.Api.Controllers;

/// <summary>
/// Инвентаризация товаров по категориям.
/// </summary>
/// <param name="inventoryService">Сервис инвентаризации</param>
[ApiController]
[Authorize(Roles = "Admin,Storekeeper")]
[Route("api/v1/inventories")]
public class InventoriesController(IInventoryService inventoryService) : ControllerBase
{
    /// <summary>
    /// Список инвентаризаций с фильтром по статусу; новые сверху. Позиции в списке не возвращаются.
    /// </summary>
    /// <param name="query">Параметры списка из строки запроса</param>
    [HttpGet]
    [ProducesResponseType<PagedResult<InventoryListItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<InventoryListItemDto>>> GetList([FromQuery] InventoryQueryDto query) =>
        Ok(await inventoryService.GetList(query));

    /// <summary>
    /// Карточка инвентаризации: товары, ожидаемое и фактическое количество, резерв.
    /// </summary>
    /// <param name="id">Идентификатор инвентаризации</param>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<InventoryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<InventoryDto>> GetById(Guid id) =>
        Ok(await inventoryService.GetById(id));

    /// <summary>
    /// Начинает инвентаризацию по категории (с подкатегориями): запоминает текущий остаток каждого товара.
    /// По категории уже идёт инвентаризация — 409.
    /// </summary>
    /// <param name="dto">Категория, кто проводит, комментарий</param>
    [HttpPost]
    [ProducesResponseType<InventoryDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<InventoryDto>> Start(InventoryCreateDto dto)
    {
        // Кто проводит — вошедший сотрудник, а не поле из запроса
        dto.CreatedBy = CurrentEmployeeName();
        var inventory = await inventoryService.Start(dto);
        return CreatedAtAction(nameof(GetById), new { id = inventory.Id }, inventory);
    }

    /// <summary>
    /// Вносит фактическое количество по товарам — можно частями и исправлять до завершения.
    /// Пустое количество означает, что позиция ещё не посчитана.
    /// </summary>
    /// <param name="id">Идентификатор инвентаризации</param>
    /// <param name="dto">Товары и сколько насчитали</param>
    [HttpPut("{id:guid}/items")]
    [ProducesResponseType<InventoryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<InventoryDto>> Count(Guid id, InventoryCountDto dto) =>
        Ok(await inventoryService.Count(id, dto));

    /// <summary>
    /// Завершает инвентаризацию: на каждую недостачу создаётся заявка на списание (причина «Утрата»),
    /// остатки меняются только после её одобрения. Не всё пересчитано — 400; уже завершена или отменена — 409.
    /// </summary>
    /// <param name="id">Идентификатор инвентаризации</param>
    [HttpPost("{id:guid}/complete")]
    [ProducesResponseType<InventoryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<InventoryDto>> Complete(Guid id) =>
        Ok(await inventoryService.Complete(id));

    /// <summary>
    /// Отменяет идущую инвентаризацию. Заявки не создаются. Уже завершена или отменена — 409.
    /// </summary>
    /// <param name="id">Идентификатор инвентаризации</param>
    [HttpPost("{id:guid}/cancel")]
    [ProducesResponseType<InventoryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<InventoryDto>> Cancel(Guid id) =>
        Ok(await inventoryService.Cancel(id));

    /// <summary>
    /// Имя вошедшего сотрудника из токена: сначала полное имя, потом логин.
    /// </summary>
    private string CurrentEmployeeName() =>
        User.FindFirst(JwtTokenService.NameClaim)?.Value
        ?? User.FindFirst(JwtTokenService.LoginClaim)?.Value
        ?? "Сотрудник";
}
