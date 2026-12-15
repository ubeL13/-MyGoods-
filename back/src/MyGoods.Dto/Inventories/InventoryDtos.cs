using System.ComponentModel.DataAnnotations;

namespace MyGoods.Dto.Inventories;

/// <summary>
/// Начало инвентаризации по категории.
/// </summary>
public class InventoryCreateDto
{
    /// <summary>
    /// Категория: пересчитываются её товары и товары всех подкатегорий.
    /// </summary>
    [Required(ErrorMessage = "Не выбрана категория.")]
    public Guid? CategoryId { get; set; }

    /// <summary>
    /// Кто проводит инвентаризацию. Необязательно: сервер берёт имя из токена и игнорирует это поле.
    /// Оставлено для обратной совместимости с фронтом.
    /// </summary>
    [MaxLength(200, ErrorMessage = "Имя не длиннее 200 символов.")]
    public string CreatedBy { get; set; } = string.Empty;

    /// <summary>
    /// Комментарий.
    /// </summary>
    [MaxLength(500, ErrorMessage = "Комментарий не длиннее 500 символов.")]
    public string? Comment { get; set; }
}

/// <summary>
/// Фактическое количество по товарам — можно вносить частями.
/// </summary>
public class InventoryCountDto
{
    /// <summary>
    /// Пересчитанные товары.
    /// </summary>
    [Required(ErrorMessage = "Укажите пересчитанные товары.")]
    [MinLength(1, ErrorMessage = "Укажите пересчитанные товары.")]
    public List<InventoryCountItemDto> Items { get; set; } = [];
}

/// <summary>
/// Фактическое количество одного товара.
/// </summary>
public class InventoryCountItemDto
{
    /// <summary>
    /// Товар из инвентаризации.
    /// </summary>
    [Required(ErrorMessage = "Не указан товар.")]
    public Guid? ProductId { get; set; }

    /// <summary>
    /// Сколько насчитали (от 0). Пусто — позиция остаётся непосчитанной.
    /// </summary>
    [Range(0, 1000000, ErrorMessage = "Количество не может быть отрицательным.")]
    public int? CountedQuantity { get; set; }
}

/// <summary>
/// Параметры списка инвентаризаций (строка запроса GET /api/v1/inventories).
/// </summary>
public class InventoryQueryDto
{
    /// <summary>
    /// Статус: InProgress, Completed, Cancelled.
    /// </summary>
    [AllowedValues(null, "InProgress", "Completed", "Cancelled",
        ErrorMessage = "status: допустимо InProgress, Completed, Cancelled.")]
    public string? Status { get; set; }

    /// <summary>
    /// Номер страницы, начиная с 1.
    /// </summary>
    [Range(1, int.MaxValue, ErrorMessage = "Номер страницы — от 1.")]
    public int Page { get; set; } = 1;

    /// <summary>
    /// Инвентаризаций на странице (1–100, по умолчанию 20).
    /// </summary>
    [Range(1, 100, ErrorMessage = "На странице от 1 до 100 инвентаризаций.")]
    public int Limit { get; set; } = 20;
}

/// <summary>
/// Инвентаризация в ответе API.
/// </summary>
/// <param name="Id">Идентификатор</param>
/// <param name="Number">Номер (выдаёт база)</param>
/// <param name="Status">Статус: InProgress, Completed, Cancelled</param>
/// <param name="CategoryId">Идентификатор категории</param>
/// <param name="CategoryName">Название категории</param>
/// <param name="CreatedBy">Кто проводит</param>
/// <param name="Comment">Комментарий</param>
/// <param name="CreatedAt">Дата начала (UTC)</param>
/// <param name="CompletedAt">Дата завершения или отмены (UTC)</param>
/// <param name="Items">Позиции инвентаризации</param>
public record InventoryDto(
    Guid Id,
    int Number,
    string Status,
    Guid CategoryId,
    string? CategoryName,
    string CreatedBy,
    string? Comment,
    DateTime CreatedAt,
    DateTime? CompletedAt,
    List<InventoryItemDto> Items);

/// <summary>
/// Позиция инвентаризации в ответе API.
/// </summary>
/// <param name="ProductId">Идентификатор товара</param>
/// <param name="Sku">Артикул</param>
/// <param name="ProductName">Название товара</param>
/// <param name="ExpectedQuantity">Сколько должно быть по учёту (на момент начала)</param>
/// <param name="Reserved">Сколько в резерве под заказы</param>
/// <param name="CountedQuantity">Сколько насчитали (пусто — не посчитано)</param>
public record InventoryItemDto(
    Guid ProductId,
    string? Sku,
    string? ProductName,
    int ExpectedQuantity,
    int Reserved,
    int? CountedQuantity);

/// <summary>
/// Строка списка инвентаризаций — без позиций, только счётчики.
/// </summary>
/// <param name="Id">Идентификатор</param>
/// <param name="Number">Номер</param>
/// <param name="Status">Статус: InProgress, Completed, Cancelled</param>
/// <param name="CreatedBy">Кто проводит</param>
/// <param name="CreatedAt">Дата начала (UTC)</param>
/// <param name="CompletedAt">Дата завершения или отмены (UTC)</param>
/// <param name="ItemsCount">Товаров в инвентаризации</param>
/// <param name="CountedCount">Из них уже посчитано</param>
/// <param name="DiscrepancyCount">Сколько посчитанных позиций не совпало с ожидаемым</param>
public record InventoryListItemDto(
    Guid Id,
    int Number,
    string Status,
    string CreatedBy,
    DateTime CreatedAt,
    DateTime? CompletedAt,
    int ItemsCount,
    int CountedCount,
    int DiscrepancyCount);
