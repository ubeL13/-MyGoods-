using System.Threading.Channels;

namespace MyGoods.Infrastructure.Auditing;

/// <summary>
/// Сообщает подписывающей службе, что появились записи. Пока записей нет, служба спит и базу не опрашивает.
/// </summary>
public class AuditSignal
{
    private readonly Channel<int> _channel = Channel.CreateUnbounded<int>();

    /// <summary>
    /// Сообщить о сохранённых записях.
    /// </summary>
    /// <param name="count">Сколько записей добавлено</param>
    public void Notify(int count) => _channel.Writer.TryWrite(count);

    /// <summary>
    /// Дождаться новых записей.
    /// </summary>
    /// <param name="cancellationToken">Отмена ожидания</param>
    public ValueTask<int> Wait(CancellationToken cancellationToken) => _channel.Reader.ReadAsync(cancellationToken);
}
