using System.Text.RegularExpressions;
using MyGoods.Core.Entities;

namespace MyGoods.Infrastructure.Auditing;

/// <summary>
/// Белый список журнала: значения каких полей можно записывать.
/// У остальных полей, в том числе добавленных позже, пишется только факт «поле изменено».
/// </summary>
public static partial class AuditCatalog
{
    /// <summary>
    /// Правило для сущности.
    /// </summary>
    /// <param name="Name">Имя в действии: order → order.created</param>
    /// <param name="Visible">Поля, значения которых попадают в журнал</param>
    public record Rule(string Name, params string[] Visible);

    /// <summary>
    /// Правило для позиции документа: она пишется внутри записи о самом документе.
    /// </summary>
    /// <param name="Parent">Тип документа</param>
    /// <param name="ParentKey">Поле со ссылкой на документ</param>
    /// <param name="Visible">Поля, значения которых попадают в журнал</param>
    public record ItemRule(Type Parent, string ParentKey, params string[] Visible);

    private static readonly Dictionary<Type, Rule> Rules = new()
    {
        [typeof(Product)] = new("product", "Sku", "Name", "Price", "CategoryId", "Manufacturer", "IsActive"),
        [typeof(Category)] = new("category", "Name", "ParentId"),
        [typeof(RemainingProduct)] = new("stock", "Quantity", "Reserved", "Min"),
        [typeof(Order)] = new("order", "Number", "Status", "CustomerId", "TotalAmount", "ShippedAt"),
        [typeof(Supply)] = new("supply", "Number", "Status", "SupplierId", "TotalAmount", "ExpectedDate", "ReceivedAt"),
        [typeof(WriteOff)] = new("writeoff", "Number", "Status", "ProductId", "Quantity", "Reason", "ReviewedAt"),
        [typeof(Inventory)] = new("inventory", "Number", "Status", "CategoryId", "CompletedAt"),
        // Персональные данные: значения не пишем, только факт изменения
        [typeof(Customer)] = new("customer"),
        [typeof(Supplier)] = new("supplier", "IsActive"),
        [typeof(Employee)] = new("employee", "Role", "IsActive")
    };

    private static readonly Dictionary<Type, ItemRule> ItemRules = new()
    {
        [typeof(OrderItem)] = new(typeof(Order), "OrderId", "ProductId", "Quantity", "PriceAtOrder"),
        [typeof(SupplyItem)] = new(typeof(Supply), "SupplyId", "ProductId", "Quantity", "PurchasePrice", "ReceivedQuantity"),
        [typeof(InventoryItem)] = new(typeof(Inventory), "InventoryId", "ProductId", "ExpectedQuantity", "ActualQuantity", "WriteOffId")
    };

    /// <summary>
    /// Служебные поля, об изменении которых не пишем. Счётчик неудачных входов и блокировка входа
    /// попадают в журнал отдельными событиями login_failed и login_locked_out.
    /// </summary>
    private static readonly HashSet<string> Ignored =
        ["Id", "CreatedAt", "UpdatedAt", "FailedLoginCount", "LockoutUntil"];

    /// <summary>
    /// Правило для типа. Для неизвестного типа все значения скрыты.
    /// </summary>
    /// <param name="type">Тип сущности</param>
    public static Rule For(Type type) =>
        Rules.TryGetValue(type, out var rule) ? rule : new Rule(type.Name.ToLowerInvariant());

    /// <summary>
    /// Правило для позиции документа или null, если это самостоятельная сущность.
    /// </summary>
    /// <param name="type">Тип сущности</param>
    public static ItemRule? ForItem(Type type) => ItemRules.GetValueOrDefault(type);

    /// <summary>
    /// Нужно ли пропустить поле.
    /// </summary>
    /// <param name="field">Имя поля</param>
    public static bool IsIgnored(string field) => Ignored.Contains(field);

    /// <summary>
    /// Прячет адреса почты, если их вписали в обычное поле, например в название товара.
    /// </summary>
    /// <param name="text">Текст</param>
    public static string HideEmails(string text) => Email().Replace(text, "[скрыто]");

    [GeneratedRegex(@"[^\s@<>""]+@[^\s@<>""]+\.[^\s@<>""]+", RegexOptions.CultureInvariant, 200)]
    private static partial Regex Email();
}
