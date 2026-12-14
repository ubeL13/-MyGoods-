namespace MyGoods.Core.Repositories;

/// <summary>Запросы для складской аналитики: движение товара по дням.</summary>
public interface IAnalyticsRepository
{
    Task<List<DailyAmount>> GetReceivedByDay(DateOnly from, DateOnly to);
    Task<List<DailyAmount>> GetShippedByDay(DateOnly from, DateOnly to);
    Task<List<DailyAmount>> GetWrittenOffByDay(DateOnly from, DateOnly to);
}

/// <summary>Движение за один день.</summary>
/// <param name="Date">День (UTC)</param>
/// <param name="Quantity">Сколько штук товара</param>
/// <param name="Documents">Сколько документов (поставок, заказов или списаний)</param>
public record DailyAmount(DateOnly Date, int Quantity, int Documents);
