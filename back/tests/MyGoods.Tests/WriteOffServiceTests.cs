using MyGoods.Application.Exceptions;
using MyGoods.Application.Services;
using MyGoods.Core.Entities;
using MyGoods.Core.Enums;
using MyGoods.Dto.WriteOffs;
using MyGoods.Tests.Fakes;

namespace MyGoods.Tests;

/// <summary>
/// Тесты сервиса заявок на списание: оформление, одобрение со списанием остатка и отклонение.
/// Вместо базы данных — заглушки репозиториев со списками в памяти.
/// </summary>
public class WriteOffServiceTests
{
    private readonly FakeWriteOffRepository _writeOffs = new();
    private readonly FakeProductRepository _products = new();
    private readonly WriteOffService _service;

    private readonly Product _shirt;

    /// <summary>
    /// Перед каждым тестом: футболка — 10 шт. на складе, из них 2 в резерве под заказы (доступно 8).
    /// </summary>
    public WriteOffServiceTests()
    {
        _shirt = new Product
        {
            Id = Guid.NewGuid(),
            Sku = "TSH-001",
            Name = "Футболка",
            Price = 1000,
            IsActive = true,
            RemainingProduct = new RemainingProduct { Quantity = 10, Reserved = 2, Min = 1 }
        };
        _products.Products.Add(_shirt);

        _service = new WriteOffService(_writeOffs, _products);
    }

    private WriteOffCreateDto Request(int quantity, string reason = "Damaged", string? comment = null) =>
        new() { ProductId = _shirt.Id, Quantity = quantity, Reason = reason, Comment = comment, CreatedBy = "Кладовщик Петров" };

    private async Task<Guid> CreatePending(int quantity) => (await _service.Create(Request(quantity))).Id;

    private static WriteOffRejectDto Because(string reason) => new() { Reason = reason };

    // ---------- Оформление ----------

    /// <summary>
    /// Заявка оформляется «На рассмотрении» с номером; остаток не меняется до одобрения.
    /// </summary>
    [Fact]
    public async Task Create_PendingWithNumber_StockUnchanged()
    {
        var writeOff = await _service.Create(Request(3));

        Assert.Equal("Pending", writeOff.Status);
        Assert.Equal(1, writeOff.Number);
        Assert.Equal("Damaged", writeOff.Reason);
        Assert.Equal("Кладовщик Петров", writeOff.CreatedBy);
        Assert.Null(writeOff.ReviewedAt);
        Assert.Equal(10, _shirt.RemainingProduct!.Quantity);
    }

    /// <summary>
    /// Для причины «Другое» комментарий обязателен.
    /// </summary>
    [Fact]
    public async Task Create_OtherWithoutComment_ThrowsValidation()
    {
        await Assert.ThrowsAsync<ValidationException>(() => _service.Create(Request(1, "Other")));
        Assert.Equal("Other", (await _service.Create(Request(1, "Other", "Упало со стеллажа"))).Reason);
    }

    /// <summary>
    /// Несуществующий товар — ValidationException, заявка не сохраняется.
    /// </summary>
    [Fact]
    public async Task Create_UnknownProduct_ThrowsValidation()
    {
        var dto = Request(1);
        dto.ProductId = Guid.NewGuid();

        await Assert.ThrowsAsync<ValidationException>(() => _service.Create(dto));
        Assert.Empty(_writeOffs.WriteOffs);
    }

    // ---------- Одобрение ----------

    /// <summary>
    /// Одобрение списывает товар со склада и запоминает дату рассмотрения.
    /// </summary>
    [Fact]
    public async Task Approve_DecreasesStock()
    {
        var id = await CreatePending(3);

        var writeOff = await _service.Approve(id);

        Assert.Equal("Approved", writeOff.Status);
        Assert.NotNull(writeOff.ReviewedAt);
        Assert.Equal(7, _shirt.RemainingProduct!.Quantity);
        Assert.Equal(2, _shirt.RemainingProduct.Reserved);
    }

    /// <summary>
    /// Можно списать ровно всё доступное (8 из 10, 2 в резерве).
    /// </summary>
    [Fact]
    public async Task Approve_AllAvailable_Allowed()
    {
        await _service.Approve(await CreatePending(8));

        Assert.Equal(2, _shirt.RemainingProduct!.Quantity);
        Assert.Equal(0, _shirt.RemainingProduct.Available);
    }

    /// <summary>
    /// Списывать можно только доступное: пока заявка ждала, часть товара ушла в резерв под заказы —
    /// одобрить нельзя, остаток не меняется, в ошибке — сколько в резерве.
    /// </summary>
    [Fact]
    public async Task Approve_MoreThanAvailable_ThrowsConflict()
    {
        var id = await CreatePending(8);
        _shirt.RemainingProduct!.Reserved = 5;

        var error = await Assert.ThrowsAsync<ConflictException>(() => _service.Approve(id));

        Assert.Contains("в резерве", error.Message);
        Assert.Equal(10, _shirt.RemainingProduct.Quantity);
    }

    /// <summary>
    /// Повторное одобрение запрещено — товар не должен списаться дважды.
    /// </summary>
    [Fact]
    public async Task Approve_Twice_ThrowsConflict()
    {
        var id = await CreatePending(3);
        await _service.Approve(id);

        await Assert.ThrowsAsync<ConflictException>(() => _service.Approve(id));
        Assert.Equal(7, _shirt.RemainingProduct!.Quantity);
    }

    /// <summary>
    /// Параллельный запрос успел рассмотреть заявку раньше: база ничего не изменила — 409, остаток не тронут.
    /// </summary>
    [Fact]
    public async Task Approve_AlreadyReviewedInDb_ThrowsConflict()
    {
        var id = await CreatePending(3);
        _writeOffs.AlreadyReviewedInDb = true;

        await Assert.ThrowsAsync<ConflictException>(() => _service.Approve(id));
        Assert.Equal(10, _shirt.RemainingProduct!.Quantity);
    }

    /// <summary>
    /// Несуществующая заявка — NotFoundException.
    /// </summary>
    [Fact]
    public async Task Approve_UnknownWriteOff_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.Approve(Guid.NewGuid()));
    }

    // ---------- Отклонение ----------

    /// <summary>
    /// Отклонение сохраняет причину и дату, остаток не меняется.
    /// </summary>
    [Fact]
    public async Task Reject_SavesReason_StockUnchanged()
    {
        var id = await CreatePending(3);

        var writeOff = await _service.Reject(id, Because("  Брак не подтвердился "));

        Assert.Equal("Rejected", writeOff.Status);
        Assert.Equal("Брак не подтвердился", writeOff.RejectionReason);
        Assert.NotNull(writeOff.ReviewedAt);
        Assert.Equal(10, _shirt.RemainingProduct!.Quantity);
    }

    /// <summary>
    /// Без причины отклонить нельзя.
    /// </summary>
    [Fact]
    public async Task Reject_EmptyReason_ThrowsValidation()
    {
        var id = await CreatePending(3);

        await Assert.ThrowsAsync<ValidationException>(() => _service.Reject(id, Because("   ")));
        Assert.Equal(WriteOffStatus.Pending, _writeOffs.WriteOffs.Single().Status);
    }

    /// <summary>
    /// Рассмотренную заявку нельзя рассмотреть ещё раз: ни одобрить отклонённую, ни отклонить одобренную.
    /// </summary>
    [Fact]
    public async Task ReviewedWriteOff_CannotBeReviewedAgain()
    {
        var approved = await CreatePending(1);
        var rejected = await CreatePending(1);
        await _service.Approve(approved);
        await _service.Reject(rejected, Because("Нет брака"));

        await Assert.ThrowsAsync<ConflictException>(() => _service.Reject(approved, Because("Поздно")));
        await Assert.ThrowsAsync<ConflictException>(() => _service.Approve(rejected));
        Assert.Equal(9, _shirt.RemainingProduct!.Quantity);
    }

    // ---------- Список ----------

    /// <summary>
    /// Список фильтруется по статусу и причине.
    /// </summary>
    [Fact]
    public async Task GetList_FilterByStatusAndReason()
    {
        await _service.Approve(await CreatePending(1));
        await CreatePending(1);
        await _service.Create(Request(1, "Lost"));

        var pending = await _service.GetList(new WriteOffQueryDto { Status = "Pending" });
        var lost = await _service.GetList(new WriteOffQueryDto { Reason = "Lost" });

        Assert.Equal(2, pending.Meta.Total);
        Assert.Equal(3, Assert.Single(lost.Data).Number);
    }
}
