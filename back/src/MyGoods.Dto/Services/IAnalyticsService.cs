using MyGoods.Dto.Analytics;

namespace MyGoods.Dto.Services;

/// <summary>
/// Сервис складской аналитики.
/// </summary>
public interface IAnalyticsService
{
    /// <summary>
    /// Поставки, отправки и списания по дням за период. Период не больше года; начало позже конца — ValidationException (400).
    /// </summary>
    /// <param name="query">Период</param>
    Task<MovementsDto> GetMovements(MovementsQueryDto query);
}
