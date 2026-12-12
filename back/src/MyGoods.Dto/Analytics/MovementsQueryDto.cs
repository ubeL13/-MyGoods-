using System.ComponentModel.DataAnnotations;

namespace MyGoods.Dto.Analytics;

/// <summary>
/// Период для аналитики движения (строка запроса).
/// </summary>
public class MovementsQueryDto
{
    /// <summary>
    /// Первый день периода (например, "2026-11-01").
    /// </summary>
    [Required(ErrorMessage = "Дата начала обязательна.")]
    public DateOnly DateFrom { get; set; }

    /// <summary>
    /// Последний день периода (включительно, например, "2026-11-30").
    /// </summary>
    [Required(ErrorMessage = "Дата окончания обязательна.")]
    public DateOnly DateTo { get; set; }
}
