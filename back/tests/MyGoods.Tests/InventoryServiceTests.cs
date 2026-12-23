using MyGoods.Application.Exceptions;
using MyGoods.Application.Services;
using MyGoods.Core.Entities;
using MyGoods.Core.Enums;
using MyGoods.Dto.Inventories;
using MyGoods.Tests.Fakes;

namespace MyGoods.Tests;

/// <summary>
/// Тесты сервиса инвентаризации: снимок остатков, пересчёт, заявки на недостачу при завершении, отмена.
/// Вместо базы данных — заглушки репозиториев со списками в памяти.
/// </summary>
public class InventoryServiceTests
{
    private readonly FakeProductRepository _products = new();
    private readonly FakeCategoryRepository _categories = new();
    private readonly FakeInventoryRepository _inventories;
    private readonly InventoryService _service;

    private readonly Category _clothes;
    private readonly Category _jackets;
    private readonly Category _empty;
    private readonly Product _parka;
    private readonly Product _bomber;
    private readonly Product _shirt;

    /// <summary>
    /// Перед каждым тестом: «Одежда» → «Куртки» (парка 10 шт. и 2 в резерве, бомбер без записи остатка)
    /// и футболка в «Одежде»; отдельно пустая категория.
    /// </summary>
    public InventoryServiceTests()
    {
        _clothes = new Category { Id = Guid.NewGuid(), Name = "Одежда" };
        _jackets = new Category { Id = Guid.NewGuid(), Name = "Куртки", ParentId = _clothes.Id };
        _empty = new Category { Id = Guid.NewGuid(), Name = "Пустая" };
        _categories.Categories.AddRange([_clothes, _jackets, _empty]);

        _parka = NewProduct("JKT-001", "Парка", _jackets, stock: 10, reserved: 2);
        _bomber = NewProduct("JKT-002", "Бомбер", _jackets, stock: null);
        _shirt = NewProduct("TSH-001", "Футболка", _clothes, stock: 5);
        _products.Products.AddRange([_parka, _bomber, _shirt]);

        _inventories = new FakeInventoryRepository(_products);
        _service = new InventoryService(_inventories, _categories);
    }

    private static Product NewProduct(string sku, string name, Category category, int? stock, int reserved = 0) => new()
    {
        Id = Guid.NewGuid(),
        Sku = sku,
        Name = name,
        Price = 1000,
        IsActive = true,
        CategoryId = category.Id,
        RemainingProduct = stock == null
            ? null
            : new RemainingProduct { Quantity = stock.Value, Reserved = reserved, Min = 1 }
    };

    private InventoryCreateDto ForCategory(Category category) =>
        new() { CategoryId = category.Id, CreatedBy = "Кладовщик Петров" };

    private static InventoryCountDto Counted(params (Product Product, int Counted)[] rows) =>
        new() { Items = rows.Select(r => new InventoryCountItemDto { ProductId = r.Product.Id, CountedQuantity = r.Counted }).ToList() };

    private static int CountedCount(InventoryDto inventory) =>
        inventory.Items.Count(i => i.CountedQuantity != null);

    // ---------- Начало ----------

    /// <summary>
    /// В инвентаризацию попадают товары категории и подкатегорий; ожидаемое — остаток на складе,
    /// включая резерв (он физически лежит на складе); нет записи остатка — 0.
    /// </summary>
    [Fact]
    public async Task Start_TakesProductsOfSubcategories_SnapshotsStock()
    {
        var inventory = await _service.Start(ForCategory(_clothes));

        Assert.Equal("InProgress", inventory.Status);
        Assert.Equal(1, inventory.Number);
        Assert.Equal("Одежда", inventory.CategoryName);
        Assert.Equal(3, inventory.Items.Count);
        Assert.All(inventory.Items, i => Assert.Null(i.CountedQuantity));

        var parka = inventory.Items.Single(i => i.Sku == "JKT-001");
        Assert.Equal(10, parka.ExpectedQuantity);
        Assert.Equal(2, parka.Reserved);

        var bomber = inventory.Items.Single(i => i.Sku == "JKT-002");
        Assert.Equal(0, bomber.ExpectedQuantity);
        Assert.Equal(0, bomber.Reserved);
    }

    /// <summary>
    /// Вторая инвентаризация, пока первая идёт, — ConflictException, даже если категория другая:
    /// иначе «Одежда» и «Куртки» пересекутся по товарам.
    /// </summary>
    [Fact]
    public async Task Start_SecondInProgress_ThrowsConflict()
    {
        await _service.Start(ForCategory(_jackets));

        await Assert.ThrowsAsync<ConflictException>(() => _service.Start(ForCategory(_clothes)));
    }

    /// <summary>
    /// Два запроса одновременно прошли проверку, но в базе успел сохраниться другой, — ConflictException,
    /// и лишняя инвентаризация не появляется.
    /// </summary>
    [Fact]
    public async Task Start_AnotherStartedInParallel_ThrowsConflict()
    {
        _inventories.StartedInParallel = true;

        await Assert.ThrowsAsync<ConflictException>(() => _service.Start(ForCategory(_jackets)));

        Assert.Empty(_inventories.Inventories);
    }

    /// <summary>
    /// Пустая или несуществующая категория — ValidationException, инвентаризация не создаётся.
    /// </summary>
    [Fact]
    public async Task Start_EmptyOrUnknownCategory_ThrowsValidation()
    {
        var unknown = new InventoryCreateDto { CategoryId = Guid.NewGuid(), CreatedBy = "К" };

        await Assert.ThrowsAsync<ValidationException>(() => _service.Start(ForCategory(_empty)));
        await Assert.ThrowsAsync<ValidationException>(() => _service.Start(unknown));
        Assert.Empty(_inventories.Inventories);
    }

    /// <summary>
    /// Кто проводит, обязателен: имя из одних пробелов — ValidationException.
    /// </summary>
    [Fact]
    public async Task Start_BlankCreatedBy_ThrowsValidation()
    {
        var dto = new InventoryCreateDto { CategoryId = _jackets.Id, CreatedBy = "   " };

        await Assert.ThrowsAsync<ValidationException>(() => _service.Start(dto));
    }

    // ---------- Пересчёт ----------

    /// <summary>
    /// Пересчёт можно вносить частями: непосчитанные позиции остаются пустыми.
    /// </summary>
    [Fact]
    public async Task Count_Partially_LeavesOtherItemsUncounted()
    {
        var id = (await _service.Start(ForCategory(_jackets))).Id;

        var result = await _service.Count(id, Counted((_parka, 7)));

        Assert.Equal(7, result.Items.Single(i => i.Sku == "JKT-001").CountedQuantity);
        Assert.Null(result.Items.Single(i => i.Sku == "JKT-002").CountedQuantity);
        Assert.Equal(1, CountedCount(result));
    }

    /// <summary>
    /// Пустое количество означает «ещё не посчитано» и сбрасывает уже введённое значение,
    /// чтобы ошибочную цифру можно было стереть.
    /// </summary>
    [Fact]
    public async Task Count_NullQuantity_ResetsPreviousValue()
    {
        var id = (await _service.Start(ForCategory(_jackets))).Id;
        await _service.Count(id, Counted((_parka, 7)));

        var result = await _service.Count(id, new InventoryCountDto
        {
            Items =
            [
                new InventoryCountItemDto { ProductId = _parka.Id, CountedQuantity = null },
                new InventoryCountItemDto { ProductId = _bomber.Id, CountedQuantity = 0 }
            ]
        });

        Assert.Null(result.Items.Single(i => i.Sku == "JKT-001").CountedQuantity);
        Assert.Equal(0, result.Items.Single(i => i.Sku == "JKT-002").CountedQuantity);
    }

    /// <summary>
    /// Товар не из инвентаризации или один товар дважды — ValidationException.
    /// </summary>
    [Fact]
    public async Task Count_ForeignOrDuplicateProduct_ThrowsValidation()
    {
        var id = (await _service.Start(ForCategory(_jackets))).Id;

        await Assert.ThrowsAsync<ValidationException>(() => _service.Count(id, Counted((_shirt, 1))));
        await Assert.ThrowsAsync<ValidationException>(() => _service.Count(id, Counted((_parka, 1), (_parka, 2))));
    }

    /// <summary>
    /// В завершённую инвентаризацию нельзя вносить количество.
    /// </summary>
    [Fact]
    public async Task Count_AfterComplete_ThrowsConflict()
    {
        var id = (await _service.Start(ForCategory(_jackets))).Id;
        await _service.Count(id, Counted((_parka, 10), (_bomber, 0)));
        await _service.Complete(id);

        await Assert.ThrowsAsync<ConflictException>(() => _service.Count(id, Counted((_parka, 1))));
    }

    // ---------- Завершение ----------

    /// <summary>
    /// Завершить, пока не всё пересчитано, нельзя — в ошибке названы непосчитанные товары.
    /// </summary>
    [Fact]
    public async Task Complete_NotEverythingCounted_ThrowsValidation()
    {
        var id = (await _service.Start(ForCategory(_jackets))).Id;
        await _service.Count(id, Counted((_parka, 10)));

        var error = await Assert.ThrowsAsync<ValidationException>(() => _service.Complete(id));

        Assert.Contains("Бомбер", error.Message);
        Assert.Equal(InventoryStatus.InProgress, _inventories.Inventories.Single().Status);
    }

    /// <summary>
    /// На недостачу создаётся заявка на списание «Утрата» на разницу; совпадение и излишек — без заявок.
    /// Остатки при завершении не меняются — только после одобрения заявки.
    /// </summary>
    [Fact]
    public async Task Complete_ShortageCreatesWriteOff_StockUnchanged()
    {
        var id = (await _service.Start(ForCategory(_clothes))).Id;
        await _service.Count(id, Counted((_parka, 7), (_bomber, 1), (_shirt, 5)));

        var result = await _service.Complete(id);

        Assert.Equal("Completed", result.Status);
        Assert.NotNull(result.CompletedAt);

        var writeOff = Assert.Single(_inventories.SavedWriteOffs);
        Assert.Equal(_parka.Id, writeOff.ProductId);
        Assert.Equal(3, writeOff.Quantity);
        Assert.Equal(WriteOffReason.Lost, writeOff.Reason);
        Assert.Equal(WriteOffStatus.Pending, writeOff.Status);
        Assert.Equal("Кладовщик Петров", writeOff.CreatedBy);

        // Ссылка на заявку сохранена в позиции инвентаризации
        var parkaItem = _inventories.Inventories.Single().Items.Single(i => i.ProductId == _parka.Id);
        Assert.Equal(writeOff.Id, parkaItem.WriteOffId);
        Assert.Equal(10, _parka.RemainingProduct!.Quantity);
    }

    /// <summary>
    /// Излишек при завершении сразу увеличивает остаток: заявка нужна только на недостачу.
    /// </summary>
    [Fact]
    public async Task Complete_SurplusIncreasesStockImmediately()
    {
        var id = (await _service.Start(ForCategory(_jackets))).Id;
        await _service.Count(id, Counted((_parka, 12), (_bomber, 0)));

        var result = await _service.Complete(id);

        Assert.Equal("Completed", result.Status);
        Assert.Equal(12, _parka.RemainingProduct!.Quantity);
        Assert.Empty(_inventories.SavedWriteOffs);
    }

    /// <summary>
    /// Повторное завершение и завершение, которое параллельный запрос уже сделал в базе, — ConflictException.
    /// </summary>
    [Fact]
    public async Task Complete_TwiceOrAlreadyFinishedInDb_ThrowsConflict()
    {
        var first = (await _service.Start(ForCategory(_jackets))).Id;
        await _service.Count(first, Counted((_parka, 10), (_bomber, 0)));
        await _service.Complete(first);

        var second = (await _service.Start(ForCategory(_jackets))).Id;
        await _service.Count(second, Counted((_parka, 9), (_bomber, 0)));
        _inventories.AlreadyFinishedInDb = true;

        await Assert.ThrowsAsync<ConflictException>(() => _service.Complete(first));
        await Assert.ThrowsAsync<ConflictException>(() => _service.Complete(second));
        Assert.Empty(_inventories.SavedWriteOffs);
    }

    // ---------- Отмена ----------

    /// <summary>
    /// Отмена идущей инвентаризации: заявки не создаются, после неё по категории можно начать новую.
    /// </summary>
    [Fact]
    public async Task Cancel_InProgress_ThenNewCanStart()
    {
        var id = (await _service.Start(ForCategory(_jackets))).Id;
        await _service.Count(id, Counted((_parka, 1), (_bomber, 0)));

        var cancelled = await _service.Cancel(id);

        Assert.Equal("Cancelled", cancelled.Status);
        Assert.NotNull(cancelled.CompletedAt);
        Assert.Empty(_inventories.SavedWriteOffs);
        Assert.Equal(2, (await _service.Start(ForCategory(_jackets))).Number);
        await Assert.ThrowsAsync<ConflictException>(() => _service.Cancel(id));
    }

    /// <summary>
    /// Несуществующая инвентаризация — NotFoundException.
    /// </summary>
    [Fact]
    public async Task Complete_UnknownInventory_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.Complete(Guid.NewGuid()));
    }

    // ---------- Список ----------

    /// <summary>
    /// В списке — счётчики позиций: сколько всего, сколько посчитано и сколько не совпало с ожидаемым.
    /// </summary>
    [Fact]
    public async Task GetList_CountsCountedAndDiscrepancies()
    {
        var id = (await _service.Start(ForCategory(_clothes))).Id;
        await _service.Count(id, Counted((_parka, 7), (_bomber, 1), (_shirt, 5)));

        var page = await _service.GetList(new InventoryQueryDto());

        var row = Assert.Single(page.Data);
        Assert.Equal(3, row.ItemsCount);
        Assert.Equal(3, row.CountedCount);

        // Парка: 7 вместо 10 — недостача; бомбер: 1 вместо 0 — излишек; футболка совпала
        Assert.Equal(2, row.DiscrepancyCount);
        Assert.Equal(1, page.Meta.Total);
    }

    /// <summary>
    /// Фильтр по статусу отбирает только инвентаризации в этом статусе.
    /// </summary>
    [Fact]
    public async Task GetList_FiltersByStatus()
    {
        var cancelled = (await _service.Start(ForCategory(_jackets))).Id;
        await _service.Cancel(cancelled);
        var active = (await _service.Start(ForCategory(_clothes))).Id;

        Assert.Equal(2, (await _service.GetList(new InventoryQueryDto())).Data.Count);

        var inProgress = await _service.GetList(new InventoryQueryDto { Status = "InProgress" });
        Assert.Equal(active, Assert.Single(inProgress.Data).Id);

        var cancelledPage = await _service.GetList(new InventoryQueryDto { Status = "Cancelled" });
        Assert.Equal(cancelled, Assert.Single(cancelledPage.Data).Id);

        Assert.Empty((await _service.GetList(new InventoryQueryDto { Status = "Completed" })).Data);
    }
}
