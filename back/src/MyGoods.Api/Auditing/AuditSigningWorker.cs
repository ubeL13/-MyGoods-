using MyGoods.Infrastructure.Auditing;

namespace MyGoods.Api.Auditing;

/// <summary>
/// Фоновая служба: закрывает пакет, когда набралось BatchSize записей или прошло BatchSeconds с первой из них.
/// </summary>
/// <param name="scopeFactory">Создаёт подписывающий сервис</param>
/// <param name="signal">Сигнал о новых записях</param>
/// <param name="keyFile">Файл ключа</param>
/// <param name="options">Настройки журнала</param>
/// <param name="logger">Логгер</param>
public class AuditSigningWorker(
    IServiceScopeFactory scopeFactory,
    AuditSignal signal,
    AuditKeyFile keyFile,
    AuditOptions options,
    ILogger<AuditSigningWorker> logger) : BackgroundService
{
    private bool _keyWarningShown;

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            // Записи, которые не успели подписать до прошлой остановки
            await SignAll(stoppingToken);

            while (true)
            {
                await WaitForBatch(stoppingToken);
                await SignAll(stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Остановка сервера: подписываем остаток, не дожидаясь срока
            await SignAll(CancellationToken.None);
        }
    }

    private async Task WaitForBatch(CancellationToken stoppingToken)
    {
        var count = await signal.Wait(stoppingToken);

        using var timer = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        timer.CancelAfter(TimeSpan.FromSeconds(options.BatchSeconds));
        try
        {
            while (count < options.BatchSize)
                count += await signal.Wait(timer.Token);
        }
        catch (OperationCanceledException) when (!stoppingToken.IsCancellationRequested)
        {
            // Вышло время: подписываем неполный пакет
        }
    }

    private async Task SignAll(CancellationToken cancellationToken)
    {
        if (!keyFile.Exists)
        {
            if (!_keyWarningShown)
                logger.LogWarning("Ключ журнала не создан: записи хешируются, но не подписываются. Выполните audit init (см. back/readme.md).");
            _keyWarningShown = true;
            return;
        }

        try
        {
            int signed;
            do
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                signed = await scope.ServiceProvider.GetRequiredService<AuditSigner>().SignNext(cancellationToken);
            } while (signed > 0);
        }
        catch (AuditIntegrityException exception)
        {
            logger.LogCritical("Журнал действий не подписан: {Reason} Проверьте его командой audit verify.", exception.Message);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Например, база временно недоступна: записи не потеряны, попробуем со следующим пакетом
            logger.LogError(exception, "Не удалось подписать пакет журнала, повторим позже.");
            signal.Notify(0);
        }
    }
}
