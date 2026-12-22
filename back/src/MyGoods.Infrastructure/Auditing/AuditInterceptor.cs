using System.Data.Common;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using MyGoods.Core.Entities;
using MyGoods.Infrastructure.Data;
using Npgsql;
using NpgsqlTypes;

namespace MyGoods.Infrastructure.Auditing;

/// <summary>
/// Пишет журнал действий. Собирает изменения при сохранении и добавляет записи последним шагом
/// перед подтверждением той же транзакции: изменение без записи в журнале сохраниться не может.
/// </summary>
/// <param name="actor">Кто выполняет запрос</param>
/// <param name="signal">Сигнал подписывающей службе</param>
public class AuditInterceptor(IAuditActor actor, AuditSignal signal) : SaveChangesInterceptor, IDbTransactionInterceptor
{
    /// <summary>
    /// Номер блокировки PostgreSQL: записи в цепочку добавляются строго по одной транзакции.
    /// </summary>
    private const long ChainLock = 7_201_001;

    private static readonly JsonSerializerOptions Json = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private int _written;

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (eventData.Context is AppDbContext context)
        {
            // Одиночный INSERT/UPDATE EF по умолчанию выполняет без транзакции, а журналу она нужна всегда
            context.Database.AutoTransactionBehavior = AutoTransactionBehavior.Always;

            if (context.Database.CurrentTransaction == null)
                context.Audit.Clear();

            Collect(context);
        }

        return ValueTask.FromResult(result);
    }

    /// <inheritdoc />
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result) =>
        throw new NotSupportedException("Используйте SaveChangesAsync: синхронное сохранение журнал не поддерживает.");

    /// <inheritdoc />
    public override Task SaveChangesFailedAsync(DbContextErrorEventData eventData, CancellationToken cancellationToken = default)
    {
        (eventData.Context as AppDbContext)?.Audit.Clear();
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public ValueTask<DbTransaction> TransactionStartedAsync(
        DbConnection connection, TransactionEndEventData eventData, DbTransaction result, CancellationToken cancellationToken = default)
    {
        (eventData.Context as AppDbContext)?.Audit.ClearTransactional();
        return ValueTask.FromResult(result);
    }

    /// <inheritdoc />
    public Task TransactionRolledBackAsync(
        DbTransaction transaction, TransactionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        (eventData.Context as AppDbContext)?.Audit.Clear();
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public InterceptionResult TransactionCommitting(
        DbTransaction transaction, TransactionEventData eventData, InterceptionResult result) =>
        // Синхронно подтверждает транзакции dotnet ef, когда применяет миграции: в журнал там писать нечего
        eventData.Context is AppDbContext context && context.Audit.Take().Count > 0
            ? throw new NotSupportedException("Используйте CommitAsync: синхронное подтверждение журнал не поддерживает.")
            : result;

    /// <inheritdoc />
    public async ValueTask<InterceptionResult> TransactionCommittingAsync(
        DbTransaction transaction, TransactionEventData eventData, InterceptionResult result, CancellationToken cancellationToken = default)
    {
        _written = 0;
        if (eventData.Context is AppDbContext context)
        {
            var events = context.Audit.Take();
            if (events.Count > 0)
            {
                await Append((NpgsqlTransaction)transaction, events, cancellationToken);
                _written = events.Count;
            }
        }

        return result;
    }

    /// <inheritdoc />
    public Task TransactionCommittedAsync(
        DbTransaction transaction, TransactionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        if (_written > 0)
            signal.Notify(_written);

        _written = 0;
        return Task.CompletedTask;
    }

    /// <summary>
    /// Добавляет записи в конец цепочки.
    /// </summary>
    private async Task Append(NpgsqlTransaction transaction, List<AuditEvent> events, CancellationToken cancellationToken)
    {
        var connection = transaction.Connection!;
        long id = 0;
        var hash = AuditCrypto.Genesis;

        // Блокировка держится до конца транзакции. Она берётся последней, поэтому ждать приходится
        // только чужое подтверждение, и взаимной блокировки с остатками товаров не бывает.
        await using (var last = new NpgsqlCommand(
            $"""
             SELECT pg_advisory_xact_lock({ChainLock});
             SELECT "Id", "Hash" FROM "AuditRecords" ORDER BY "Id" DESC LIMIT 1;
             """, connection, transaction))
        await using (var reader = await last.ExecuteReaderAsync(cancellationToken))
        {
            await reader.NextResultAsync(cancellationToken);
            if (await reader.ReadAsync(cancellationToken))
            {
                id = reader.GetInt64(0);
                hash = reader.GetString(1);
            }
        }

        var now = AuditCrypto.UtcNow();
        var records = new List<AuditRecord>(events.Count);
        foreach (var item in events)
        {
            // Номер документа (заказ №16) база присвоила при сохранении
            if (item.Added?.Metadata.FindProperty("Number") != null)
                item.Details["changes"]!["Number"] = Change(null, item.Added.Property("Number").CurrentValue);

            var record = new AuditRecord
            {
                Id = ++id,
                OccurredAt = now,
                ActorId = item.ActorId ?? actor.Id,
                ActorRole = item.ActorRole ?? actor.Role,
                RequestId = actor.RequestId,
                Action = item.Action,
                EntityType = item.EntityType,
                EntityId = item.EntityId,
                Result = item.Result,
                Details = item.Details.ToJsonString(Json),
                PrevHash = hash,
                Hash = string.Empty
            };
            record.Hash = hash = AuditCrypto.HashRecord(record);
            records.Add(record);
        }

        await using var insert = new NpgsqlCommand(
            """
            INSERT INTO "AuditRecords"
                ("Id", "OccurredAt", "ActorId", "ActorRole", "RequestId", "Action", "EntityType", "EntityId", "Result", "Details", "PrevHash", "Hash")
            SELECT * FROM unnest(@id, @at, @actor, @role, @request, @action, @type, @entity, @result, @details, @prev, @hash)
            """, connection, transaction);
        Add("id", NpgsqlDbType.Bigint, records.Select(r => r.Id).ToArray());
        Add("at", NpgsqlDbType.TimestampTz, records.Select(r => r.OccurredAt).ToArray());
        Add("actor", NpgsqlDbType.Uuid, records.Select(r => r.ActorId).ToArray());
        Add("role", NpgsqlDbType.Text, records.Select(r => r.ActorRole).ToArray());
        Add("request", NpgsqlDbType.Text, records.Select(r => r.RequestId).ToArray());
        Add("action", NpgsqlDbType.Text, records.Select(r => r.Action).ToArray());
        Add("type", NpgsqlDbType.Text, records.Select(r => r.EntityType).ToArray());
        Add("entity", NpgsqlDbType.Uuid, records.Select(r => r.EntityId).ToArray());
        Add("result", NpgsqlDbType.Text, records.Select(r => r.Result).ToArray());
        Add("details", NpgsqlDbType.Text, records.Select(r => r.Details).ToArray());
        Add("prev", NpgsqlDbType.Text, records.Select(r => r.PrevHash).ToArray());
        Add("hash", NpgsqlDbType.Text, records.Select(r => r.Hash).ToArray());
        await insert.ExecuteNonQueryAsync(cancellationToken);

        void Add(string name, NpgsqlDbType type, object value) =>
            insert.Parameters.Add(new NpgsqlParameter(name, NpgsqlDbType.Array | type) { Value = value });
    }

    /// <summary>
    /// Собирает изменения сущностей, которые EF сейчас сохранит.
    /// </summary>
    private static void Collect(AppDbContext context)
    {
        var transactionId = context.Database.CurrentTransaction?.TransactionId;
        var entries = context.ChangeTracker.Entries()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .Where(e => e.Entity is not (AuditRecord or AuditBatch))
            .ToList();

        var documents = new Dictionary<Guid, AuditEvent>();
        foreach (var entry in entries.Where(e => AuditCatalog.ForItem(e.Metadata.ClrType) == null))
        {
            var auditEvent = entry.Entity is RefreshToken token ? DescribeSession(entry, token) : Describe(entry);
            if (auditEvent == null)
                continue;

            context.Audit.Add(auditEvent, transactionId);
            documents[(Guid)entry.Property("Id").CurrentValue!] = auditEvent;
        }

        // Позиции заказа, поставки и инвентаризации пишем внутри записи о самом документе
        foreach (var entry in entries)
        {
            var rule = AuditCatalog.ForItem(entry.Metadata.ClrType);
            if (rule == null)
                continue;

            var changes = Changes(entry, rule.Visible);
            if (changes.Count == 0)
                continue;

            var parentId = (Guid)entry.Property(rule.ParentKey).CurrentValue!;
            if (!documents.TryGetValue(parentId, out var document))
            {
                document = new AuditEvent
                {
                    Action = $"{AuditCatalog.For(rule.Parent).Name}.items_changed",
                    EntityType = rule.Parent.Name,
                    EntityId = parentId
                };
                context.Audit.Add(document, transactionId);
                documents[parentId] = document;
            }

            if (document.Details["items"] is not JsonArray items)
                document.Details["items"] = items = [];

            items.Add(new JsonObject
            {
                ["state"] = entry.State.ToString(),
                ["productId"] = entry.Property("ProductId").CurrentValue?.ToString(),
                ["changes"] = changes
            });
        }
    }

    private static AuditEvent? Describe(EntityEntry entry)
    {
        var rule = AuditCatalog.For(entry.Metadata.ClrType);
        var changes = Changes(entry, rule.Visible);
        if (entry.State == EntityState.Modified && changes.Count == 0)
            return null;

        // Остаток показываем по товару: своего названия у него нет
        var id = entry.Entity is RemainingProduct stock ? stock.ProductId : (Guid)entry.Property("Id").CurrentValue!;

        return new AuditEvent
        {
            Action = $"{rule.Name}.{ActionName(entry, changes)}",
            EntityType = entry.Metadata.ClrType.Name,
            EntityId = id,
            Details = new JsonObject { ["changes"] = changes },
            Added = entry.State == EntityState.Added ? entry : null
        };
    }

    private static string ActionName(EntityEntry entry, JsonObject changes)
    {
        if (entry.Entity is RemainingProduct)
            return "changed";
        if (entry.State == EntityState.Added)
            return "created";
        if (entry.State == EntityState.Deleted)
            return "deleted";
        if (changes.ContainsKey("Status"))
            return entry.Property("Status").CurrentValue!.ToString()!.ToLowerInvariant();
        if (changes.ContainsKey("IsActive"))
            return entry.Property("IsActive").CurrentValue is true ? "activated" : "deactivated";
        if (changes.ContainsKey("PasswordHash"))
            return "password_changed";

        return changes.ContainsKey("Role") ? "role_changed" : "updated";
    }

    /// <summary>
    /// Refresh-токены: обновление и завершение сессии. Начало сессии пишется как вход (login_succeeded).
    /// Сам токен и его хеш в журнал не попадают.
    /// </summary>
    private static AuditEvent? DescribeSession(EntityEntry entry, RefreshToken token)
    {
        if (entry.State != EntityState.Modified || token.RevokedAt == null || !entry.Property("RevokedAt").IsModified)
            return null;

        return new AuditEvent
        {
            Action = token.ReplacedByTokenId != null ? "session.refreshed" : "session.ended",
            EntityType = nameof(Employee),
            EntityId = token.EmployeeId,
            ActorId = token.EmployeeId
        };
    }

    private static JsonObject Changes(EntityEntry entry, string[] visible)
    {
        var changes = new JsonObject();
        foreach (var property in entry.Properties)
        {
            var name = property.Metadata.Name;
            if (AuditCatalog.IsIgnored(name))
                continue;

            var before = entry.State == EntityState.Added ? null : property.OriginalValue;
            var after = entry.State == EntityState.Deleted ? null : property.CurrentValue;
            if (Equals(before, after))
                continue;

            if (visible.Contains(name))
                // У новой записи номер ещё временный, настоящий подставит Append
                changes[name] = Change(before, property.IsTemporary ? null : after);
            else if (entry.State == EntityState.Modified)
                changes[name] = "изменено";
        }

        return changes;
    }

    /// <summary>
    /// Пара «было — стало».
    /// </summary>
    /// <param name="before">Прежнее значение</param>
    /// <param name="after">Новое значение</param>
    internal static JsonObject Change(object? before, object? after)
    {
        var change = new JsonObject();
        if (before != null)
            change["old"] = Value(before);
        if (after != null)
            change["new"] = Value(after);
        return change;
    }

    private static JsonNode? Value(object? value) => value switch
    {
        null => null,
        bool flag => flag,
        int number => number,
        long number => number,
        decimal number => number,
        DateTime time => time.ToUniversalTime().ToString("O"),
        DateOnly date => date.ToString("yyyy-MM-dd"),
        string text => AuditCatalog.HideEmails(text),
        _ => value.ToString()
    };
}
