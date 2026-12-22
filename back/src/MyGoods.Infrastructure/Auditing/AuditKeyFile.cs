using System.Security.Cryptography;
using System.Text.Json;

namespace MyGoods.Infrastructure.Auditing;

/// <summary>
/// Файл с ключом для следующего пакета. Прошлых ключей в нём нет: новый ключ записывается поверх старого.
/// </summary>
/// <param name="options">Настройки журнала</param>
public class AuditKeyFile(AuditOptions options)
{
    /// <summary>
    /// Ключ и номер пакета, который им будет подписан.
    /// </summary>
    /// <param name="Number">Номер пакета</param>
    /// <param name="Key">Ключ</param>
    public record State(long Number, byte[] Key);

    /// <summary>
    /// Путь к файлу.
    /// </summary>
    public string Path => options.KeyFile;

    /// <summary>
    /// Есть ли файл с ключом.
    /// </summary>
    public bool Exists => File.Exists(options.KeyFile);

    /// <summary>
    /// Читает текущий ключ.
    /// </summary>
    public State Read()
    {
        var state = JsonSerializer.Deserialize<State>(File.ReadAllText(options.KeyFile));
        if (state is not { Number: > 0, Key.Length: AuditCrypto.KeyBytes })
            throw new AuditIntegrityException($"Файл ключа журнала повреждён: {options.KeyFile}");

        return state;
    }

    /// <summary>
    /// Заменяет ключ на следующий, прежний затирается.
    /// </summary>
    /// <param name="current">Ключ, которым только что подписан пакет</param>
    public void Advance(State current)
    {
        Write(new State(current.Number + 1, AuditCrypto.NextKey(current.Key)));
        CryptographicOperations.ZeroMemory(current.Key);
    }

    /// <summary>
    /// Записывает ключ через временный файл: при сбое останется либо старый ключ, либо новый, но не половина файла.
    /// </summary>
    /// <param name="state">Ключ и номер пакета</param>
    public void Write(State state)
    {
        var path = System.IO.Path.GetFullPath(options.KeyFile);
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);

        var temporary = path + ".tmp";
        var fileOptions = new FileStreamOptions { Mode = FileMode.Create, Access = FileAccess.Write };
        if (!OperatingSystem.IsWindows())
            fileOptions.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;

        using (var stream = new FileStream(temporary, fileOptions))
        {
            JsonSerializer.Serialize(stream, state);
            stream.Flush(flushToDisk: true);
        }

        File.Move(temporary, path, overwrite: true);
    }
}
