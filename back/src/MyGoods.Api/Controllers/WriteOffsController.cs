using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyGoods.Api.Auth;
using MyGoods.Dto;
using MyGoods.Dto.Services;
using MyGoods.Dto.WriteOffs;

namespace MyGoods.Api.Controllers;

/// <summary>Заявки на списание товаров.</summary>
[ApiController]
[Authorize(Roles = "Admin,Storekeeper")]
[Route("api/v1/write-offs")]
public class WriteOffsController(IWriteOffService writeOffService) : ControllerBase
{
    /// <summary>Список заявок с фильтрами по статусу, причине и поиском.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<WriteOffDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<WriteOffDto>>> GetList([FromQuery] WriteOffQueryDto query) =>
        Ok(await writeOffService.GetList(query));

    /// <summary>Карточка заявки.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<WriteOffDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<WriteOffDto>> GetById(Guid id) =>
        Ok(await writeOffService.GetById(id));

    /// <summary>Создать заявку на списание.</summary>
    [HttpPost]
    [ProducesResponseType<WriteOffDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<WriteOffDto>> Create(WriteOffCreateDto dto)
    {
        // Автор заявки — вошедший сотрудник, а не поле из запроса
        dto.CreatedBy = CurrentEmployeeName();
        var writeOff = await writeOffService.Create(dto);
        return CreatedAtAction(nameof(GetById), new { id = writeOff.Id }, writeOff);
    }

    /// <summary>
    /// Одобряет заявку: товар списывается со склада, если доступного хватает
    /// (зарезервированный под заказы списать нельзя). Уже рассмотренная или не хватает товара — 409.
    /// </summary>
    /// <param name="id">Идентификатор заявки</param>
    [HttpPost("{id:guid}/approve")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType<WriteOffDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<WriteOffDto>> Approve(Guid id) =>
        Ok(await writeOffService.Approve(id));

    /// <summary>
    /// Отклоняет заявку с причиной, которую увидит кладовщик. Остаток не меняется. Уже рассмотренная — 409.
    /// </summary>
    /// <param name="id">Идентификатор заявки</param>
    /// <param name="dto">Причина отклонения, например {"reason": "Брак не подтвердился"}</param>
    [HttpPost("{id:guid}/reject")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType<WriteOffDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<WriteOffDto>> Reject(Guid id, WriteOffRejectDto dto) =>
        Ok(await writeOffService.Reject(id, dto));

    /// <summary>
    /// Имя вошедшего сотрудника из токена: сначала полное имя, потом логин.
    /// </summary>
    private string CurrentEmployeeName() =>
        User.FindFirst(JwtTokenService.NameClaim)?.Value
        ?? User.FindFirst(JwtTokenService.LoginClaim)?.Value
        ?? "Сотрудник";
}