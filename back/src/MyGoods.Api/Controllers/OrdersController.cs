using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyGoods.Api.Auth;
using MyGoods.Core.Enums;
using MyGoods.Dto;
using MyGoods.Dto.Orders;
using MyGoods.Dto.Services;

namespace MyGoods.Api.Controllers;

/// <summary>
/// Заказы покупателей.
/// </summary>
/// <param name="orderService">Сервис заказов</param>
/// <param name="securityLog">Журнал событий безопасности</param>
[ApiController]
[Authorize]
[Route("api/v1/orders")]
public class OrdersController(IOrderService orderService, SecurityLog securityLog) : ControllerBase
{
    /// <summary>
    /// Список заказов: фильтр по статусу, поиск по номеру, имени или телефону покупателя, пагинация. Новые сверху.
    /// </summary>
    /// <param name="query">Параметры списка из строки запроса</param>
    [HttpGet]
    [ProducesResponseType<PagedResult<OrderListItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<OrderListItemDto>>> GetList([FromQuery] OrderQueryDto query) =>
        Ok(await orderService.GetList(query));

    /// <summary>
    /// Карточка заказа: покупатель, адрес, позиции, сумма, статус.
    /// </summary>
    /// <param name="id">Идентификатор заказа</param>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<OrderDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderDto>> GetById(Guid id) =>
        Ok(await orderService.GetById(id));

    /// <summary>
    /// Создаёт заказ вручную (менеджер). Покупатель — существующий (customerId) или новый (newCustomer).
    /// Заказ создаётся в статусе «Новый», цены позиций фиксируются на момент создания.
    /// </summary>
    /// <param name="dto">Данные заказа</param>
    [HttpPost]
    [Authorize(Roles = "Admin,Manager")]
    [ProducesResponseType<OrderDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OrderDto>> Create(OrderCreateDto dto)
    {
        var order = await orderService.Create(dto);
        return Created($"/api/v1/orders/{order.Id}", order);
    }

    /// <summary>
    /// Меняет статус заказа (кладовщик): «Новый» → «Подтверждён» → «Собран» → «Отправлен».
    /// Недопустимый переход (например, сразу из «Нового» в «Отправлен») — 409.
    /// </summary>
    /// <param name="id">Идентификатор заказа</param>
    /// <param name="dto">Новый статус, например {"status": "Confirmed"}</param>
    [HttpPatch("{id:guid}/status")]
    [ProducesResponseType<OrderDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<OrderDto>> ChangeStatus(Guid id, OrderStatusChangeDto dto)
    {
        // Отменить заказ можно только админу и менеджеру — так же, как через POST /cancel.
        // Иначе кладовщик обошёл бы запрет на отмену, сменив статус напрямую
        if (dto.Status == nameof(OrderStatus.Cancelled) && !User.IsInRole("Admin") && !User.IsInRole("Manager"))
        {
            securityLog.Write(HttpContext, "access_denied", target: id.ToString(),
                details: "отмена заказа через смену статуса", level: LogLevel.Warning);
            return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails
            {
                Status = StatusCodes.Status403Forbidden,
                Title = "Отменить заказ может только администратор или менеджер."
            });
        }

        return Ok(await orderService.ChangeStatus(id, dto));
    }
    
    /// <summary>
    /// Отменяет заказ. Возвращает 409, если заказ уже отправлен или доставлен.
    /// </summary>
    /// <param name="id">Идентификатор заказа</param>
    [HttpPost("{id:guid}/cancel")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<ActionResult<OrderDto>> Cancel(Guid id) => Ok(await orderService.Cancel(id));

    /// <summary>
    /// Отмечает заказ как доставленный. Доступно только для отправленных заказов.
    /// </summary>
    /// <param name="id">Идентификатор заказа</param>
    [HttpPost("{id:guid}/deliver")]
    public async Task<ActionResult<OrderDto>> Deliver(Guid id) => Ok(await orderService.Deliver(id));
}
