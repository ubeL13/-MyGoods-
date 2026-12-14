using Microsoft.EntityFrameworkCore;
using MyGoods.Api.Middleware;
using MyGoods.Application.Services;
using MyGoods.Core.Repositories;
using MyGoods.Dto.Services;
using MyGoods.Infrastructure.Data;
using MyGoods.Infrastructure.Repositories;
using MyGoods.Application.Helpers;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<ICustomerRepository, CustomerRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<ISupplierRepository, SupplierRepository>();
builder.Services.AddScoped<ISupplyRepository, SupplyRepository>();
builder.Services.AddScoped<IWriteOffRepository, WriteOffRepository>();
builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>();
builder.Services.AddScoped<IInventoryRepository, InventoryRepository>();

builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<ISupplierService, SupplierService>();
builder.Services.AddScoped<ISupplyService, SupplyService>();
builder.Services.AddScoped<IWriteOffService, WriteOffService>();
builder.Services.AddScoped<IInventoryService, InventoryService>();

builder.Services.AddControllers();

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddScoped<IAnalyticsRepository, AnalyticsRepository>();
builder.Services.AddScoped<IAnalyticsService, AnalyticsService>();

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod());
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    // Описания из /// <summary> контроллеров (Api) и DTO (Dto)
    foreach (var xmlPath in Directory.GetFiles(AppContext.BaseDirectory, "MyGoods.*.xml"))
    {
        options.IncludeXmlComments(xmlPath);
    }
});

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        
        // Запускаем заполнение данных (асинхронно)
        await CategoryDataSeeder.SeedAsync(db);
        await ProductDataSeeder.SeedAsync(db);
        
        await CustomerDataSeeder.SeedAsync(db);
        await OrderDataSeeder.SeedAsync(db);
        
        await SupplierDataSeeder.SeedAsync(db);
        await SupplyDataSeeder.SeedAsync(db);
        
        await WriteOffDataSeeder.SeedAsync(db);

        // Первый администратор
        var adminLogin = builder.Configuration["Seed:AdminLogin"];
        var adminPassword = builder.Configuration["Seed:AdminPassword"];
        if (adminPassword?.Length < PasswordHelper.MinLength)
            app.Logger.LogWarning("Seed:AdminPassword короче {MinLength} символов — администратор не создан.", PasswordHelper.MinLength);
        else
            await EmployeeDataSeeder.SeedAsync(db, adminLogin, adminPassword, PasswordHelper.Hash);

        if (!await db.Employees.AnyAsync())
            app.Logger.LogWarning("Нет ни одного сотрудника: задайте Seed:AdminLogin и Seed:AdminPassword (см. README).");
    }
}

app.UseHttpsRedirection();

app.UseCors("Frontend");

app.MapControllers();

await app.RunAsync();