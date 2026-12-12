using Microsoft.EntityFrameworkCore;
using MyGoods.Core.Enums;
using MyGoods.Core.Repositories;
using MyGoods.Infrastructure.Data;

namespace MyGoods.Infrastructure.Repositories;

/// <summary>Запросы складской аналитики.</summary>
public class AnalyticsRepository(AppDbContext dbContext) : IAnalyticsRepository
{
    public async Task<List<DailyAmount>> GetReceivedByDay(DateOnly from, DateOnly to)
    {
        var (start, end) = ToUtcRange(from, to);
        var rows = await dbContext.SupplyItems
            .Where(i => i.Supply!.Status == SupplyStatus.Received && i.Supply.ReceivedAt >= start && i.Supply.ReceivedAt < end)
            .GroupBy(i => i.Supply!.ReceivedAt!.Value.Date)
            .Select(g => new { Day = g.Key, Quantity = g.Sum(i => i.ReceivedQuantity ?? 0), Documents = g.Select(i => i.SupplyId).Distinct().Count() })
            .ToListAsync();
            
        return rows.Select(r => new DailyAmount(DateOnly.FromDateTime(r.Day), r.Quantity, r.Documents)).ToList();
    }

    public async Task<List<DailyAmount>> GetShippedByDay(DateOnly from, DateOnly to)
    {
        var (start, end) = ToUtcRange(from, to);
        var rows = await dbContext.OrderItems
            .Where(i => (i.Order!.Status == OrderStatus.Shipped || i.Order.Status == OrderStatus.Delivered) && i.Order.ShippedAt >= start && i.Order.ShippedAt < end)
            .GroupBy(i => i.Order!.ShippedAt!.Value.Date)
            .Select(g => new { Day = g.Key, Quantity = g.Sum(i => i.Quantity), Documents = g.Select(i => i.OrderId).Distinct().Count() })
            .ToListAsync();
            
        return rows.Select(r => new DailyAmount(DateOnly.FromDateTime(r.Day), r.Quantity, r.Documents)).ToList();
    }

    public async Task<List<DailyAmount>> GetWrittenOffByDay(DateOnly from, DateOnly to)
    {
        var (start, end) = ToUtcRange(from, to);
        var rows = await dbContext.WriteOffs
            .Where(w => w.Status == WriteOffStatus.Approved && w.ReviewedAt >= start && w.ReviewedAt < end)
            .GroupBy(w => w.ReviewedAt!.Value.Date)
            .Select(g => new { Day = g.Key, Quantity = g.Sum(w => w.Quantity), Documents = g.Count() })
            .ToListAsync();
            
        return rows.Select(r => new DailyAmount(DateOnly.FromDateTime(r.Day), r.Quantity, r.Documents)).ToList();
    }

    private static (DateTime Start, DateTime End) ToUtcRange(DateOnly from, DateOnly to) =>
        (from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc), to.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
}
