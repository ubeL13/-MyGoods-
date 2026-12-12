using MyGoods.Application.Exceptions;
using MyGoods.Core.Repositories;
using MyGoods.Dto.Analytics;
using MyGoods.Dto.Services;

namespace MyGoods.Application.Services;

/// <summary>
/// Сервис складской аналитики: собирает движение по дням и заполняет дни без движения нулями.
/// </summary>
/// <param name="analyticsRepository">Запросы аналитики</param>
public class AnalyticsService(IAnalyticsRepository analyticsRepository) : IAnalyticsService
{
    public async Task<MovementsDto> GetMovements(MovementsQueryDto query)
    {
        if (query.DateFrom > query.DateTo)
            throw new ValidationException("Начало периода не может быть позже конца.");

        if (query.DateTo.DayNumber - query.DateFrom.DayNumber + 1 > 366)
            throw new ValidationException("Период не больше 366 дней.");

        var received = (await analyticsRepository.GetReceivedByDay(query.DateFrom, query.DateTo)).ToDictionary(r => r.Date);
        var shipped = (await analyticsRepository.GetShippedByDay(query.DateFrom, query.DateTo)).ToDictionary(s => s.Date);
        var writtenOff = (await analyticsRepository.GetWrittenOffByDay(query.DateFrom, query.DateTo)).ToDictionary(w => w.Date);

        var days = new List<DailyMovementDto>();
        
        // Проходим по каждому дню периода, чтобы заполнить пустые дни нулями
        for (var day = query.DateFrom; day <= query.DateTo; day = day.AddDays(1))
        {
            var r = received.GetValueOrDefault(day);
            var s = shipped.GetValueOrDefault(day);
            var w = writtenOff.GetValueOrDefault(day);

            days.Add(new DailyMovementDto(
                day,
                r?.Documents ?? 0, r?.Quantity ?? 0,
                s?.Documents ?? 0, s?.Quantity ?? 0,
                w?.Documents ?? 0, w?.Quantity ?? 0));
        }

        var totals = new MovementTotalsDto(
            days.Sum(d => d.SuppliesCount), days.Sum(d => d.ReceivedQuantity),
            days.Sum(d => d.OrdersCount), days.Sum(d => d.ShippedQuantity),
            days.Sum(d => d.WriteOffsCount), days.Sum(d => d.WrittenOffQuantity));

        return new MovementsDto(query.DateFrom, query.DateTo, days, totals);
    }
}
