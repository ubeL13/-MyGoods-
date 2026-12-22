using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using MyGoods.Api.Auditing;
using MyGoods.Api.Auth;
using MyGoods.Api.Middleware;
using MyGoods.Application.Services;
using MyGoods.Core.Repositories;
using MyGoods.Dto.Services;
using MyGoods.Infrastructure.Auditing;
using MyGoods.Infrastructure.Data;
using MyGoods.Infrastructure.Repositories;
using MyGoods.Application.Helpers;

var builder = WebApplication.CreateBuilder(args);

// Не сообщаем в ответах, на каком сервере работает API (заголовок «Server: Kestrel»)
builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);

// API работает под mygoods_app (только чтение и изменение строк), а миграции (dotnet ef) — под владельцем базы.
// Обе строки с паролями — в user-secrets или переменных окружения ConnectionStrings__… (см. back/readme.md)
var connectionName = EF.IsDesignTime ? "MigrationsConnection" : "DefaultConnection";
var connectionString = builder.Configuration.GetConnectionString(connectionName)
    ?? throw new InvalidOperationException(
        $"Не задана строка подключения ConnectionStrings:{connectionName} (см. back/readme.md, шаг 2.1).");

// Журнал действий: перехватчик пишет запись в той же транзакции, что и само изменение (см. back/readme.md, «Журнал действий»)
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton(builder.Configuration.GetSection("Audit").Get<AuditOptions>() ?? new AuditOptions());
builder.Services.AddSingleton<AuditSignal>();
builder.Services.AddSingleton<AuditKeyFile>();
builder.Services.AddSingleton<IAuditActor, HttpAuditActor>();
builder.Services.AddScoped<AuditInterceptor>();
builder.Services.AddScoped<AuditSigner>();
builder.Services.AddScoped<AuditVerifier>();
builder.Services.AddHostedService<AuditSigningWorker>();

builder.Services.AddDbContext<AppDbContext>((services, options) =>
    options.UseNpgsql(connectionString)
        .AddInterceptors(services.GetRequiredService<AuditInterceptor>()));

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

        // Токен живёт 15 минут, но блокировка и смена роли должны действовать сразу:
        // на каждый запрос сверяем сотрудника из токена с базой
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var services = context.HttpContext.RequestServices;
                var id = context.Principal?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
                var role = context.Principal?.FindFirst(JwtTokenService.RoleClaim)?.Value;

                var employee = Guid.TryParse(id, out var employeeId)
                    ? await services.GetRequiredService<IEmployeeRepository>().Read(employeeId)
                    : null;

                var reason = employee switch
                {
                    null => "сотрудник не найден",
                    { IsActive: false } => "сотрудник заблокирован",
                    _ when employee.Role.ToString() != role => "роль изменилась после выдачи токена",
                    _ => null
                };

                if (reason == null)
                    return;

                await services.GetRequiredService<SecurityLog>()
                    .WriteToJournal(context.HttpContext, "token_rejected", employee?.Id, target: employee?.Login ?? id, details: reason);
                context.Fail(reason);
            }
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
builder.Services.AddSingleton<SecurityLog>();

// Ограничение частоты запросов к входу с одного IP: блокировка после 5 неудачных попыток
// защищает одну учётную запись, а лимит не даёт перебирать пароли по многим логинам сразу
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(RateLimits.Login, context => RateLimits.PerIp(context, RateLimits.LoginPerMinute));
    options.AddPolicy(RateLimits.Refresh, context => RateLimits.PerIp(context, RateLimits.RefreshPerMinute));
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.RequestServices.GetRequiredService<SecurityLog>()
            .Write(context.HttpContext, "rate_limited", level: LogLevel.Warning);

        context.HttpContext.Response.Headers.RetryAfter = "60";
        await context.HttpContext.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = StatusCodes.Status429TooManyRequests,
            Title = "Слишком много запросов. Попробуйте через минуту."
        }, cancellationToken);
    };
});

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

// Команды журнала выводят только свой результат, без технических логов
if (args is ["audit", ..])
    builder.Logging.ClearProviders();

var app = builder.Build();

// Команды журнала: dotnet run --project src/MyGoods.Api -- audit verify. Сам API при этом не запускается
if (args is ["audit", ..])
{
    Environment.ExitCode = await AuditCommand.Run(app.Services, args[1..]);
    return;
}

if (!EF.IsDesignTime && !app.Environment.IsDevelopment() && !app.Services.GetRequiredService<AuditKeyFile>().Exists)
    throw new InvalidOperationException("Не создан ключ журнала действий: выполните команду audit init (см. back/readme.md).");

if (jwtKeyMissing)
    app.Logger.LogWarning("Jwt:SigningKey не задан — используется временный ключ, токены перестанут действовать после перезапуска (см. README).");

// Защитные заголовки на каждый ответ, в том числе на ошибки (OnStarting — после обработчика исключений,
// который очищает заголовки ответа)
app.Use(async (context, next) =>
{
    context.Response.OnStarting(() =>
    {
        var headers = context.Response.Headers;
        headers.XContentTypeOptions = "nosniff";
        headers.XFrameOptions = "DENY";
        headers["Referrer-Policy"] = "no-referrer";

        // API отдаёт только JSON: ему не нужны ни скрипты, ни встраивание. Swagger UI — страница со скриптами,
        // поэтому для него (только в разработке) политика не задаётся
        if (!context.Request.Path.StartsWithSegments("/swagger"))
        {
            headers.ContentSecurityPolicy = "default-src 'none'; frame-ancestors 'none'";
            // Ответы с токенами и данными склада не кешируются браузером и прокси
            headers.CacheControl = "no-store";
        }

        return Task.CompletedTask;
    });

    await next();
});

// Снаружи обработчика ошибок: здесь уже виден итоговый код ответа
app.UseMiddleware<RejectedRequestMiddleware>();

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

app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

await app.RunAsync();