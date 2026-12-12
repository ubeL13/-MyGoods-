using Microsoft.AspNetCore.Mvc;
using MyGoods.Dto.Analytics;
using MyGoods.Dto.Services;

namespace MyGoods.Api.Controllers;

/// <summary>Складская аналитика для дашборда администратора.</summary>
[ApiController]
[Route("api/v1/analytics/warehouse")]
public class AnalyticsController(IAnalyticsService analyticsService) : ControllerBase
{
    /// <summary>
    /// Поставки, отправки заказов и списания по дням за период (по UTC).
    /// </summary>
    /// <param name="query">Период: dateFrom, dateTo (например, ?dateFrom=2026-12-01&amp;dateTo=2026-12-09)</param>
    [HttpGet("movements")]
    [ProducesResponseType<MovementsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<MovementsDto>> GetMovements([FromQuery] MovementsQueryDto query) =>
        Ok(await analyticsService.GetMovements(query));
}
