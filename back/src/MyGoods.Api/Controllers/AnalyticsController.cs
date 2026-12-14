using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyGoods.Dto.Analytics;
using MyGoods.Dto.Services;

namespace MyGoods.Api.Controllers;

/// <summary>Складская аналитика для дашборда администратора.</summary>
[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/v1/analytics/warehouse")]
public class AnalyticsController(IAnalyticsService analyticsService) : ControllerBase
{
    /// <summary>
    /// Поставки, отправки заказов и списания по дням за период (дни по UTC).
    /// Без параметров — последние 30 дней. Максимальный период — 92 дня.
    /// </summary>
    [HttpGet("movements")]
    [ProducesResponseType<MovementsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<MovementsDto>> GetMovements([FromQuery] MovementsQueryDto query) =>
        Ok(await analyticsService.GetMovements(query));
}
