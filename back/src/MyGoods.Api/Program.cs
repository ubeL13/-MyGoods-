using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using MyGoods.Api.Auth;
using MyGoods.Api.Middleware;
using MyGoods.Application.Services;
using MyGoods.Core.Repositories;
using MyGoods.Dto.Services;
using MyGoods.Infrastructure.Data;
using MyGoods.Infrastructure.Repositories;
using MyGoods.Application.Helpers;

var builder = WebApplication.CreateBuilder(args);

// API работает под mygoods_app (только чтение и изменение строк), а миграции (dotnet ef) — под владельцем базы.
// Обе строки с паролями — в user-secrets или переменных окружения ConnectionStrings__… (см. back/readme.md)
var connectionName = EF.IsDesignTime ? "MigrationsConnection" : "DefaultConnection";
var connectionString = builder.Configuration.GetConnectionString(connectionName)
    ?? throw new InvalidOperationException(
        $"Не задана строка подключения ConnectionStrings:{connectionName} (см. back/readme.md, шаг 2.1).");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

// JWT: ключ подписи — секрет, задаётся через user-secrets или переменную окружения Jwt__SigningKey (см. README).
// В разработке без ключа API всё равно запускается со случайным ключом (токены живут до перезапуска),
// чтобы у команды не ломались запуск и dotnet ef; вне разработки без ключа запуск запрещён.
var jwtOptions = builder.Configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();
var jwtKeyMissing = Encoding.UTF8.GetByteCount(jwtOptions.SigningKey) < JwtOptions.MinKeyBytes;
if (jwtKeyMissing)
{
    if (!builder.Environment.IsDevelopment())
        throw new InvalidOperationException(
            $"Не задан ключ подписи JWT (Jwt:SigningKey, не короче {JwtOptions.MinKeyBytes} байт).");

    jwtOptions.SigningKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(JwtOptions.MinKeyBytes));
}

builder.Services.AddSingleton(jwtOptions);
builder.Services.AddSingleton<ITokenService, JwtTokenService>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // Claims читаем как есть («role», «name»), без переименования в длинные URI Microsoft
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SigningKey)),
            NameClaimType = JwtTokenService.NameClaim,
            RoleClaimType = JwtTokenService.RoleClaim,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });
builder.Services.AddAuthorization(options =>
{
    // По умолчанию закрыто всё: без токена — 401. Открыты только login/refresh/logout ([AllowAnonymous])
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});
builder.Services.AddSingleton<IAuthorizationMiddlewareResultHandler, AuthorizationProblemDetailsHandler>();

builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<ICustomerRepository, CustomerRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<ISupplierRepository, SupplierRepository>();
builder.Services.AddScoped<ISupplyRepository, SupplyRepository>();
builder.Services.AddScoped<IWriteOffRepository, WriteOffRepository>();
builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>();
builder.Services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
builder.Services.AddScoped<IInventoryRepository, InventoryRepository>();

builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<ISupplierService, SupplierService>();
builder.Services.AddScoped<ISupplyService, SupplyService>();
builder.Services.AddScoped<IWriteOffService, WriteOffService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IEmployeeService, EmployeeService>();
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
            .AllowAnyMethod()
            // Refresh-токен ходит в httpOnly-cookie — браузер отправит её только с credentials
            .AllowCredentials());
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    // Описания из /// <summary> контроллеров (Api) и DTO (Dto)
    foreach (var xmlPath in Directory.GetFiles(AppContext.BaseDirectory, "MyGoods.*.xml"))
    {
        options.IncludeXmlComments(xmlPath);
    }

    // Кнопка «Authorize» в Swagger: вставить access-токен из POST /api/v1/auth/login
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Name = "Authorization",
        Description = "Токен из POST /api/v1/auth/login"
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

if (jwtKeyMissing)
    app.Logger.LogWarning("Jwt:SigningKey не задан — используется временный ключ, токены перестанут действовать после перезапуска (см. README).");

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

        // Тестовые менеджер и кладовщик — только в Development, пароли из user-secrets
        await EmployeeDataSeeder.SeedDevelopmentUsersAsync(
            db,
            builder.Configuration["Seed:ManagerLogin"],
            builder.Configuration["Seed:ManagerPassword"],
            builder.Configuration["Seed:StorekeeperLogin"],
            builder.Configuration["Seed:StorekeeperPassword"],
            PasswordHelper.Hash);

        if (!await db.Employees.AnyAsync())
            app.Logger.LogWarning("Нет ни одного сотрудника: задайте Seed:AdminLogin и Seed:AdminPassword (см. README).");
    }
}

app.UseHttpsRedirection();

app.UseCors("Frontend");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

await app.RunAsync();