using Microsoft.EntityFrameworkCore;
using MyGoods.Core.Entities;
using MyGoods.Core.Enums;

namespace MyGoods.Infrastructure.Data;

/// <summary>
/// Класс-сидер для начального заполнения базы заявками на списание.
/// </summary>
public static class WriteOffDataSeeder
{
    /// <summary>
    /// Создаёт заявки в разных статусах, если их ещё нет. Остаток по одобренной заявке уменьшается,
    /// как при одобрении через API.
    /// </summary>
    /// <param name="db">Контекст базы данных</param>
    public static async Task SeedAsync(AppDbContext db)
    {
        if (await db.WriteOffs.AnyAsync())
            return;

        var products = await db.Products.Include(p => p.RemainingProduct).ToListAsync();

        // Товары берём по артикулу, а не по позиции в списке, чтобы не зависеть от сортировки
        var tshirt = products.FirstOrDefault(p => p.Sku == "TSH-001");
        var jacket = products.FirstOrDefault(p => p.Sku == "JKT-001");
        var phone = products.FirstOrDefault(p => p.Sku == "PHN-001");
        var laptop = products.FirstOrDefault(p => p.Sku == "NB-001");

        if (tshirt?.RemainingProduct == null || jacket?.RemainingProduct == null || phone == null || laptop == null)
            return; // Ждём, пока отработают сидеры товаров

        var now = DateTime.UtcNow;

        // 1. Одобрена — товар уже списан со склада
        var approved = new WriteOff
        {
            ProductId = jacket.Id,
            Quantity = 1,
            Reason = WriteOffReason.Damaged,
            Comment = "Порван рукав при разгрузке",
            CreatedBy = "Кладовщик Петров",
            CreatedAt = now.AddDays(-6),
            Status = WriteOffStatus.Approved,
            ReviewedAt = now.AddDays(-5)
        };

        // Остаток уменьшаем только если доступного хватает — так же проверяет одобрение через API
        if (jacket.RemainingProduct.Available >= approved.Quantity)
            jacket.RemainingProduct.Quantity -= approved.Quantity;
        else
            approved = null;

        // 2. Отклонена — остаток не менялся
        var rejected = new WriteOff
        {
            ProductId = laptop.Id,
            Quantity = 1,
            Reason = WriteOffReason.Damaged,
            Comment = "Царапина на крышке",
            CreatedBy = "Кладовщик Петров",
            CreatedAt = now.AddDays(-4),
            Status = WriteOffStatus.Rejected,
            ReviewedAt = now.AddDays(-3),
            RejectionReason = "Царапина косметическая — продаём со скидкой, не списываем"
        };

        // 3–4. На рассмотрении — остаток изменится только после одобрения
        var pendingExpired = new WriteOff
        {
            ProductId = tshirt.Id,
            Quantity = 2,
            Reason = WriteOffReason.Expired,
            CreatedBy = "Кладовщик Сидорова",
            CreatedAt = now.AddDays(-2)
        };

        var pendingOther = new WriteOff
        {
            ProductId = phone.Id,
            Quantity = 1,
            Reason = WriteOffReason.Other,
            Comment = "Демонстрационный образец с витрины",
            CreatedBy = "Кладовщик Сидорова",
            CreatedAt = now.AddDays(-1)
        };

        // Сохраняем по одной в порядке дат, чтобы номера заявок шли по времени
        foreach (var writeOff in new[] { approved, rejected, pendingExpired, pendingOther })
        {
            if (writeOff == null)
                continue;

            db.WriteOffs.Add(writeOff);
            await db.SaveChangesAsync();
        }
    }
}
