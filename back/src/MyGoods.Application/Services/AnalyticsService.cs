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
    private const int DefaultDays = 30;
    private const int MaxDays = 92;

    /// <inheritdoc />
    public async Task<MovementsDto> GetMovements(MovementsQueryDto query)
    {
        var to = query.DateTo ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var from = query.DateFrom ?? to.AddDays(-(DefaultDays - 1));

        if (from > to)
            throw new ValidationException("Дата начала периода не может быть позже даты окончания.");

        if (to.DayNumber - from.DayNumber + 1 > MaxDays)
            throw new ValidationException($"Период не может быть длиннее {MaxDays} дней.");

        var received = (await analyticsRepository.GetReceivedByDay(from, to)).ToDictionary(r => r.Date);
        var shipped = (await analyticsRepository.GetShippedByDay(from, to)).ToDictionary(s => s.Date);
        var writtenOff = (await analyticsRepository.GetWrittenOffByDay(from, to)).ToDictionary(w => w.Date);

        var days = new List<DailyMovementDto>();
        for (var day = from; day <= to; day = day.AddDays(1))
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

        return new MovementsDto(from, to, days, totals);
    }
}
