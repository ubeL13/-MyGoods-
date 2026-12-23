using Microsoft.EntityFrameworkCore;
using MyGoods.Core.Entities;
using MyGoods.Core.Enums;
using MyGoods.Infrastructure.Auditing;

namespace MyGoods.Infrastructure.Data;

/// <summary>
/// Контекст базы данных MyGoods (PostgreSQL).
/// Здесь регистрируются таблицы и настраиваются связи между сущностями.
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    /// <summary>
    /// Индекс, который не даёт начать вторую инвентаризацию, пока идёт первая.
    /// </summary>
    public const string OnlyOneInventoryInProgress = "IX_Inventories_OnlyOneInProgress";

    /// <summary>
    /// Действия, которые попадут в журнал при подтверждении текущей транзакции.
    /// </summary>
    public AuditBuffer Audit { get; } = new();

    /// <summary>
    /// Журнал действий.
    /// </summary>
    public DbSet<AuditRecord> AuditRecords => Set<AuditRecord>();

    /// <summary>
    /// Подписанные пакеты журнала.
    /// </summary>
    public DbSet<AuditBatch> AuditBatches => Set<AuditBatch>();

    /// <summary>
    /// Категории товаров.
    /// </summary>
    public DbSet<Category> Categories => Set<Category>();

    /// <summary>
    /// Товары.
    /// </summary>
    public DbSet<Product> Products => Set<Product>();

    /// <summary>
    /// Остатки товаров на складе.
    /// </summary>
    public DbSet<RemainingProduct> RemainingProducts => Set<RemainingProduct>();

    /// <summary>
    /// Покупатели.
    /// </summary>
    public DbSet<Customer> Customers => Set<Customer>();

    /// <summary>
    /// Заказы.
    /// </summary>
    public DbSet<Order> Orders => Set<Order>();

    /// <summary>
    /// Позиции заказов.
    /// </summary>
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    
    /// <summary>
    /// Поставщик товаров.
    /// </summary>
    public DbSet<Supplier> Suppliers => Set<Supplier>();

    /// <summary>
    /// Поставки товара от поставщиков.
    /// </summary>
    public DbSet<Supply> Supplies => Set<Supply>();

    /// <summary>
    /// Позиции поставок.
    /// </summary>
    public DbSet<SupplyItem> SupplyItems => Set<SupplyItem>();
    
    /// <summary>
    /// Заявки на списание товаров.
    /// </summary>
    public DbSet<WriteOff> WriteOffs => Set<WriteOff>();
    
	/// <summary>
    /// Инвентаризации.
    /// </summary>
    public DbSet<Inventory> Inventories => Set<Inventory>();

    /// <summary>
    /// Позиции инвентаризаций.
    /// </summary>
    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();

    /// <summary>
    /// Сотрудники (учётные записи для входа).
    /// </summary>
    public DbSet<Employee> Employees => Set<Employee>();

    /// <summary>
    /// Refresh-токены сотрудников (в базе только хеши).
    /// </summary>
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    /// <summary>
    /// Настройка модели: ключи, обязательные поля, связи.
    /// </summary>
    /// <param name="modelBuilder">Построитель модели EF Core</param>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Category>(entity =>
        {
            entity.Property(c => c.Name).IsRequired().HasMaxLength(100);
            entity.Property(c => c.Description).HasMaxLength(500);

            // Нельзя удалить категорию, у которой есть подкатегории
            entity.HasOne(c => c.Parent)
                .WithMany(c => c.Children)
                .HasForeignKey(c => c.ParentId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.Property(p => p.Sku).IsRequired().HasMaxLength(50);
            entity.HasIndex(p => p.Sku).IsUnique();

            entity.Property(p => p.Name).IsRequired().HasMaxLength(200);
            entity.Property(p => p.Price).HasPrecision(12, 2);
            entity.Property(p => p.Description).HasMaxLength(1000);
            entity.Property(p => p.Manufacturer).HasMaxLength(100);

            // Нельзя удалить категорию, в которой есть товары
            entity.HasOne(p => p.Category)
                .WithMany(c => c.Products)
                .HasForeignKey(p => p.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(p => p.RemainingProduct)
                .WithOne(r => r.Product)
                .HasForeignKey<RemainingProduct>(r => r.ProductId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<RemainingProduct>(entity =>
        {
            // Защита на уровне базы: резерв не бывает отрицательным и не больше, чем лежит на складе
            entity.ToTable(t => t.HasCheckConstraint(
                "CK_RemainingProducts_Reserved",
                "\"Reserved\" >= 0 AND \"Reserved\" <= \"Quantity\""));
        });

        modelBuilder.Entity<Customer>(entity =>
        {
            entity.HasKey(c => c.Id);

            entity.Property(c => c.Name).IsRequired().HasMaxLength(200);
            entity.Property(c => c.Phone).IsRequired().HasMaxLength(20);
            entity.Property(c => c.Email).HasMaxLength(150);
            entity.Property(c => c.Address).HasMaxLength(500);

            // Индекс на телефон для быстрого поиска клиента
            entity.HasIndex(c => c.Phone).IsUnique();
            
            // Нельзя удалить клиента, пока в базе есть связанные заказы
            entity.HasMany(c => c.Orders)
                .WithOne(o => o.Customer)
                .HasForeignKey(o => o.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasKey(o => o.Id);

            // Номер заказа генерируется базой автоматически
            entity.Property(o => o.Number).UseIdentityAlwaysColumn();
            entity.HasIndex(o => o.Number).IsUnique();

            entity.Property(o => o.DeliveryAddress).IsRequired().HasMaxLength(500);
            entity.Property(o => o.TotalAmount).HasPrecision(12, 2);

            // Индекс по покупателю и дате
            entity.HasIndex(o => new { o.CustomerId, o.CreatedAt });

            // При удалении заказа удаляются и его позиции
            entity.HasMany(o => o.Items)
                .WithOne(i => i.Order)
                .HasForeignKey(i => i.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.HasKey(oi => oi.Id);
            
            entity.Property(oi => oi.PriceAtOrder).HasPrecision(12, 2);

            // Нельзя удалить товар из каталога, если он уже присутствует в оформленных заказах
            entity.HasOne(oi => oi.Product)
                .WithMany()
                .HasForeignKey(oi => oi.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            // Один и тот же товар не должен встречаться в одном заказе дважды отдельными строками
            entity.HasIndex(oi => new { oi.OrderId, oi.ProductId }).IsUnique();
        });
        
        modelBuilder.Entity<Supplier>(entity =>
        {
            entity.HasKey(s => s.Id);

            entity.Property(s => s.Name)
                .IsRequired()
                .HasMaxLength(200);

            // Уникальный индекс
            entity.HasIndex(s => s.Name)
                .IsUnique();

            entity.Property(s => s.Inn)
                .HasMaxLength(12);

            entity.Property(s => s.ContactPerson)
                .HasMaxLength(200);
            
            entity.Property(s => s.Phone)
                .IsRequired()
                .HasMaxLength(20);

            entity.Property(s => s.Email)
                .HasMaxLength(150);

            entity.Property(s => s.Address)
                .HasMaxLength(500);

            entity.Property(s => s.IsActive)
                .HasDefaultValue(true);
        
            // Поставщика с поставками удалить нельзя — только перевести в архив
            entity.HasMany(s => s.Supplies)
                .WithOne(s => s.Supplier)
                .HasForeignKey(s => s.SupplierId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Supply>(entity =>
        {
            entity.HasKey(s => s.Id);

            // Номер поставки генерируется базой автоматически, как у заказа
            entity.Property(s => s.Number).UseIdentityAlwaysColumn();
            entity.HasIndex(s => s.Number).IsUnique();

            entity.Property(s => s.Comment).HasMaxLength(500);
            entity.Property(s => s.TotalAmount).HasPrecision(12, 2);

            // Индекс для списка поставок поставщика по дате
            entity.HasIndex(s => new { s.SupplierId, s.CreatedAt });

            // При удалении поставки удаляются и её позиции
            entity.HasMany(s => s.Items)
                .WithOne(i => i.Supply)
                .HasForeignKey(i => i.SupplyId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SupplyItem>(entity =>
        {
            entity.HasKey(si => si.Id);

            entity.Property(si => si.PurchasePrice).HasPrecision(12, 2);

            // Нельзя удалить товар из каталога, если он есть в поставках
            entity.HasOne(si => si.Product)
                .WithMany()
                .HasForeignKey(si => si.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            // Один товар — одна строка в поставке
            entity.HasIndex(si => new { si.SupplyId, si.ProductId }).IsUnique();

            // Защита на уровне базы: количество и цена положительные,
            // принять можно от 0 до заказанного количества
            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_SupplyItems_Quantity", "\"Quantity\" > 0");
                t.HasCheckConstraint("CK_SupplyItems_PurchasePrice", "\"PurchasePrice\" > 0");
                t.HasCheckConstraint(
                    "CK_SupplyItems_ReceivedQuantity",
                    "\"ReceivedQuantity\" IS NULL OR (\"ReceivedQuantity\" >= 0 AND \"ReceivedQuantity\" <= \"Quantity\")");
            });
        });
        
        modelBuilder.Entity<WriteOff>(entity =>
        {
            entity.HasKey(w => w.Id);

            // Номер заявки генерируется базой автоматически, как у заказов и поставок
            entity.Property(w => w.Number).UseIdentityAlwaysColumn();
            entity.HasIndex(w => w.Number).IsUnique();

            entity.Property(w => w.CreatedBy)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(w => w.Comment)
                .HasMaxLength(500);

            entity.Property(w => w.RejectionReason)
                .HasMaxLength(500);

            // Товар нельзя удалить, если на него есть заявки
            entity.HasOne(w => w.Product)
                .WithMany()
                .HasForeignKey(w => w.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            // Защита на уровне базы: нельзя списать 0 или отрицательное количество
            entity.ToTable(t => t.HasCheckConstraint("CK_WriteOffs_Quantity", "\"Quantity\" > 0"));
        });

        modelBuilder.Entity<Employee>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Login).IsRequired().HasMaxLength(50);
            entity.HasIndex(e => e.Login).IsUnique();
            entity.Property(e => e.FullName).IsRequired().HasMaxLength(200);
            entity.Property(e => e.PasswordHash).IsRequired().HasMaxLength(500);
            entity.Property(e => e.FailedLoginCount).HasDefaultValue(0);
        });

        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.HasKey(t => t.Id);
            entity.Property(t => t.TokenHash).IsRequired().HasMaxLength(64);
            entity.HasIndex(t => t.TokenHash).IsUnique();
            entity.HasIndex(t => t.EmployeeId);

            // При удалении сотрудника удаляются и его сессии
            entity.HasOne(t => t.Employee)
                .WithMany()
                .HasForeignKey(t => t.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Inventory>(entity =>
        {
            entity.HasKey(i => i.Id);
            
            // Номер инвентаризации генерируется базой автоматически
            entity.Property(i => i.Number).UseIdentityAlwaysColumn();
            entity.HasIndex(i => i.Number).IsUnique();
            entity.Property(i => i.CreatedBy).IsRequired().HasMaxLength(200);
            entity.Property(i => i.Comment).HasMaxLength(500);
            
            // Индекс для быстрого поиска активной инвентаризации по категории
            entity.HasIndex(i => new { i.CategoryId, i.Status });

            // Активной может быть только одна инвентаризация: проверку в сервисе два одновременных
            // запроса проходят оба, а индекс пропустит только один
            entity.HasIndex(i => i.Status)
                .IsUnique()
                .HasFilter($"\"Status\" = {(int)InventoryStatus.InProgress}")
                .HasDatabaseName(OnlyOneInventoryInProgress);

            // Нельзя удалить категорию, если по ней была инвентаризация
            entity.HasOne(i => i.Category)
                .WithMany()
                .HasForeignKey(i => i.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            // Если удалить инвентаризацию, её позиции удалятся автоматически
            entity.HasMany(i => i.Items)
                .WithOne(it => it.Inventory)
                .HasForeignKey(it => it.InventoryId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<InventoryItem>(entity =>
        {
            entity.HasKey(it => it.Id);
            
            // В одной инвентаризации один товар может быть только один раз
            entity.HasIndex(it => new { it.InventoryId, it.ProductId }).IsUnique();

            // Товар нельзя удалить, если он есть в истории инвентаризаций
            entity.HasOne(it => it.Product)
                .WithMany()
                .HasForeignKey(it => it.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            // Заявку на списание нельзя удалить, если она привязана к инвентаризации
            entity.HasOne(it => it.WriteOff)
                .WithMany()
                .HasForeignKey(it => it.WriteOffId)
                .OnDelete(DeleteBehavior.Restrict);

            // Защита на уровне БД: количества не могут быть отрицательными
            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_InventoryItems_Expected", "\"ExpectedQuantity\" >= 0");
                t.HasCheckConstraint("CK_InventoryItems_Actual", "\"ActualQuantity\" IS NULL OR \"ActualQuantity\" >= 0");
            });
        });

        modelBuilder.Entity<AuditRecord>(entity =>
        {
            entity.HasKey(r => r.Id);
            // Номер выдаёт журнал, а не база: последовательность PostgreSQL оставляет пропуски
            entity.Property(r => r.Id).ValueGeneratedNever();
            entity.Property(r => r.ActorRole).HasMaxLength(20);
            entity.Property(r => r.RequestId).HasMaxLength(100);
            entity.Property(r => r.Action).HasMaxLength(60);
            entity.Property(r => r.EntityType).HasMaxLength(60);
            entity.Property(r => r.Result).HasMaxLength(20);
            entity.Property(r => r.PrevHash).HasMaxLength(64);
            entity.Property(r => r.Hash).HasMaxLength(64);
        });

        modelBuilder.Entity<AuditBatch>(entity =>
        {
            entity.HasKey(b => b.Number);
            entity.Property(b => b.Number).ValueGeneratedNever();
            entity.Property(b => b.LastHash).HasMaxLength(64);
            entity.Property(b => b.PrevMac).HasMaxLength(64);
            entity.Property(b => b.Mac).HasMaxLength(64);
        });
    }
}
