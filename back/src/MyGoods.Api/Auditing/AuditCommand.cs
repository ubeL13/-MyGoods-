using System.Data.Common;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using MyGoods.Core.Entities;
using MyGoods.Infrastructure.Auditing;
using MyGoods.Infrastructure.Data;

namespace MyGoods.Api.Auditing;

/// <summary>
/// Команды журнала действий: init — создать ключ, show — показать последние записи, verify — проверить журнал.
/// </summary>
public static class AuditCommand
{
    private const string Help = """
        Команды журнала действий:
          audit init --out <файл>             создать ключ; начальный ключ сохранится в файл для проверяющего
          audit show [--last 20]              показать последние записи
          audit verify [--key-file <файл>]    проверить журнал; без файла подписи не проверяются
        """;

    /// <summary>
    /// Выполняет команду. Возвращает код завершения: 0 — успешно, 1 — журнал нарушен, 2 — ошибка в команде.
    /// </summary>
    /// <param name="services">Сервисы приложения</param>
    /// <param name="args">Аргументы после слова audit</param>
    public static async Task<int> Run(IServiceProvider services, string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        await using var scope = services.CreateAsyncScope();
        try
        {
            return args.FirstOrDefault() switch
            {
                "init" => await Init(scope.ServiceProvider, Option(args, "--out"), args.Contains("--force")),
                "show" => await Show(scope.ServiceProvider, int.TryParse(Option(args, "--last"), out var last) ? last : 20),
                "verify" => await Verify(scope.ServiceProvider, Option(args, "--key-file")),
                _ => Fail(Help)
            };
        }
        catch (Exception exception) when (exception is AuditIntegrityException or IOException or UnauthorizedAccessException)
        {
            return Fail(exception.Message);
        }
        catch (DbException exception)
        {
            return Fail($"Ошибка базы: {exception.Message}\nПроверьте, что база запущена, а миграции применены (dotnet ef database update).");
        }
    }

    private static async Task<int> Init(IServiceProvider services, string? output, bool force)
    {
        var keyFile = services.GetRequiredService<AuditKeyFile>();
        if (output == null)
            return Fail("Укажите, куда сохранить начальный ключ: audit init --out <файл>");
        if (File.Exists(output))
            return Fail($"Файл {output} уже есть, выберите другое имя.");
        if (await services.GetRequiredService<AppDbContext>().AuditBatches.AnyAsync())
            return Fail("В базе уже есть подписанные пакеты: новый ключ к ним не подойдёт.");
        if (keyFile.Exists && !force)
            return Fail($"Ключ уже есть: {keyFile.Path}. Если база создана заново, повторите с --force.");

        // Начальный ключ на сервере не остаётся: там лежит только следующий, а назад по нему не вернуться
        var initial = RandomNumberGenerator.GetBytes(AuditCrypto.KeyBytes);
        await using (var stream = new FileStream(output, FileMode.CreateNew))
            await stream.WriteAsync(Encoding.ASCII.GetBytes(Convert.ToBase64String(initial)));
        keyFile.Write(new AuditKeyFile.State(1, AuditCrypto.NextKey(initial)));

        Console.WriteLine($"Начальный ключ для проверки: {Path.GetFullPath(output)}");
        Console.WriteLine("Перенесите его с сервера в надёжное место и не кладите в git: восстановить его нельзя.");
        Console.WriteLine($"Текущий ключ сервера: {keyFile.Path}");
        return 0;
    }

    private static async Task<int> Verify(IServiceProvider services, string? path)
    {
        byte[]? key = null;
        if (path != null)
        {
            var buffer = new byte[AuditCrypto.KeyBytes];
            if (!Convert.TryFromBase64String((await File.ReadAllTextAsync(path)).Trim(), buffer, out var length) || length != buffer.Length)
                return Fail($"В файле {path} нет начального ключа журнала.");
            key = buffer;
        }

        var report = await services.GetRequiredService<AuditVerifier>().Verify(key);

        Console.WriteLine($"Записей: {report.Records}, пакетов: {report.Batches}, ещё не подписано: {report.Unsigned}");
        Console.WriteLine(key == null
            ? "Имитовставки не проверялись: укажите начальный ключ через --key-file."
            : "Имитовставки проверены начальным ключом.");
        if (report.OldestUnsigned < DateTime.UtcNow.AddMinutes(-1))
            Console.WriteLine("Внимание: есть неподписанные записи старше минуты. Они подпишутся, когда API запущен и создан ключ.");

        if (report.Problems.Count == 0)
        {
            Console.WriteLine("ЖУРНАЛ ЦЕЛ");
            return 0;
        }

        Console.WriteLine($"ЖУРНАЛ НАРУШЕН, проблем: {report.Problems.Count}");
        foreach (var problem in report.Problems.Take(20))
            Console.WriteLine($"  - {problem}");
        return 1;
    }

    private static async Task<int> Show(IServiceProvider services, int last)
    {
        var context = services.GetRequiredService<AppDbContext>();
        var records = await context.AuditRecords.AsNoTracking()
            .OrderByDescending(r => r.Id).Take(Math.Clamp(last, 1, 1000)).ToListAsync();
        records.Reverse();

        // Логины и названия берём из таблиц только для показа, в самом журнале их нет
        var logins = await context.Employees.AsNoTracking().ToDictionaryAsync(e => e.Id, e => e.Login);
        var products = await context.Products.AsNoTracking().ToDictionaryAsync(p => p.Id, p => p.Name);
        var numbers = await context.Orders.AsNoTracking().ToDictionaryAsync(o => o.Id, o => o.Number);

        foreach (var record in records)
        {
            var who = record.ActorId is { } actor ? logins.GetValueOrDefault(actor, actor.ToString()) : record.ActorRole ?? "не вошёл";
            Console.WriteLine($"№{record.Id}  {record.OccurredAt.ToLocalTime():dd.MM.yyyy HH:mm:ss}  {who}  "
                              + $"{Title(record.Action)}{Target(record)}{(record.Result == "ok" ? "" : "  [ОТКЛОНЕНО]")}");
            foreach (var line in Lines(record))
                Console.WriteLine($"      {line}");
            Console.WriteLine($"      hash {record.Hash[..16]}…  предыдущий {record.PrevHash[..16]}…");
        }

        return 0;

        string Target(AuditRecord record) => record.EntityId is not { } id ? "" : record.EntityType switch
        {
            nameof(Employee) => $": {logins.GetValueOrDefault(id, id.ToString())}",
            nameof(Product) or nameof(RemainingProduct) => $": {products.GetValueOrDefault(id, id.ToString())}",
            nameof(Order) => $": №{numbers.GetValueOrDefault(id)}",
            _ => $": {id}"
        };

        IEnumerable<string> Lines(AuditRecord record)
        {
            var details = JsonNode.Parse(record.Details)!.AsObject();
            if (details["route"] is { } route)
                yield return $"{route} {details["status"]}".TrimEnd();
            if (details["sessions"] is { } sessions)
                yield return $"закрыто сессий: {sessions}";
            if (details["changes"] is JsonObject { Count: > 0 } changes)
                yield return Describe(changes);
            foreach (var item in details["items"] as JsonArray ?? [])
            {
                var name = Guid.TryParse(item!["productId"]?.ToString(), out var id) ? products.GetValueOrDefault(id, id.ToString()) : "?";
                yield return $"позиция «{name}»: {Describe(item["changes"]!.AsObject(), "ProductId")}";
            }
        }
    }

    private static string Describe(JsonObject changes, string? skip = null) =>
        string.Join(", ", changes.Where(c => c.Key != skip).Select(c => c.Value is JsonObject change
            ? change["old"] == null ? $"{c.Key} = {change["new"]}" : $"{c.Key}: {change["old"]} → {change["new"]?.ToString() ?? "пусто"}"
            : $"{c.Key} изменено"));

    private static string Title(string action) => action switch
    {
        "order.created" => "создал заказ",
        "order.confirmed" => "подтвердил заказ",
        "order.assembled" => "собрал заказ",
        "order.shipped" => "отправил заказ",
        "order.delivered" => "отметил доставку заказа",
        "order.cancelled" => "отменил заказ",
        "stock.changed" => "изменился остаток",
        "product.created" => "добавил товар",
        "product.updated" => "изменил товар",
        "product.deactivated" => "снял товар с продажи",
        "product.activated" => "вернул товар в продажу",
        "category.created" => "добавил категорию",
        "category.updated" => "изменил категорию",
        "category.deleted" => "удалил категорию",
        "customer.created" => "добавил покупателя",
        "customer.updated" => "изменил покупателя",
        "supplier.created" => "добавил поставщика",
        "supplier.updated" => "изменил поставщика",
        "supplier.deactivated" => "убрал поставщика в архив",
        "supplier.activated" => "вернул поставщика из архива",
        "supply.created" => "оформил поставку",
        "supply.received" => "принял поставку",
        "supply.cancelled" => "отменил поставку",
        "writeoff.created" => "создал заявку на списание",
        "writeoff.approved" => "одобрил списание",
        "writeoff.rejected" => "отклонил списание",
        "inventory.created" => "начал инвентаризацию",
        "inventory.items_changed" => "внёс пересчёт",
        "inventory.completed" => "завершил инвентаризацию",
        "inventory.cancelled" => "отменил инвентаризацию",
        "employee.created" => "добавил сотрудника",
        "employee.updated" => "изменил сотрудника",
        "employee.role_changed" => "сменил роль",
        "employee.password_changed" => "сменил пароль",
        "employee.deactivated" => "заблокировал сотрудника",
        "employee.activated" => "разблокировал сотрудника",
        "session.refreshed" => "обновил сессию",
        "session.ended" => "вышел",
        "session.all_revoked" => "закрыты все сессии",
        "security.login_succeeded" => "вошёл",
        "security.login_failed" => "неудачный вход",
        "security.login_locked_out" => "вход временно заблокирован",
        "security.refresh_rejected" => "сессия не обновлена",
        "security.token_rejected" => "токен отклонён",
        "security.access_denied" => "отказ в доступе",
        "request.rejected" => "изменение отклонено",
        _ => action
    };

    private static string? Option(string[] args, string name)
    {
        var index = Array.IndexOf(args, name);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }

    private static int Fail(string message)
    {
        Console.Error.WriteLine(message);
        return 2;
    }
}
