//Асарматова Томирис, ЕПИ-2-23.  Конвертер пакетов задач. Задание 3.

using System.Collections.Concurrent;
using ProblemConverter.Inspection;

namespace ProblemConverter.Api.Services;

/// Загруженный пакет.
/// <param name="Id">Внутренний идентификатор.</param>
/// <param name="Owner">Кто загрузил.</param>
/// <param name="FileName">Имя исходного файла.</param>
/// <param name="Path">Где файл лежит.</param>
/// <param name="SizeBytes">Размер файла.</param>
/// <param name="UploadedAt">Когда загружен.</param>
/// <param name="Examination">Итог проверки при загрузке.</param>
public sealed record StoredPackage(
    string Id,
    string Owner,
    string FileName,
    string Path,
    long SizeBytes,
    DateTimeOffset UploadedAt,
    PackageExamination Examination);

/// Готовый результат преобразования.
/// <param name="Id">Внутренний идентификатор.</param>
/// <param name="PackageId">Из какого загруженного пакета получен.</param>
/// <param name="Owner">Кому принадлежит.</param>
/// <param name="FromFormat">Формат источника.</param>
/// <param name="ToFormat">Формат получателя.</param>
/// <param name="FileName">Имя файла для скачивания.</param>
/// <param name="Path">Где лежит готовый архив.</param>
/// <param name="SizeBytes">Размер архива.</param>
/// <param name="CreatedAt">Когда получен.</param>
/// <param name="Warnings">Замечания конвертации.</param>
public sealed record StoredConversion(
    string Id,
    string PackageId,
    string Owner,
    string FromFormat,
    string ToFormat,
    string FileName,
    string Path,
    long SizeBytes,
    DateTimeOffset CreatedAt,
    IReadOnlyList<string> Warnings);

/// Загруженные пакеты и полученные из них архивы.
/// Сведения живут в памяти, файлы — на диске рядом с приложением.
public sealed class PackageStore
{
    private readonly AppPaths _paths;
    private readonly ConcurrentDictionary<string, StoredPackage> _packages = new();
    private readonly ConcurrentDictionary<string, StoredConversion> _conversions = new();

    public PackageStore(AppPaths paths) => _paths = paths;

    /// Сохраняет загруженный файл на диск и возвращает его будущий
    /// идентификатор вместе с путём.
    public async Task<(string Id, string Path)> SaveUploadAsync(string fileName, Stream content,
        CancellationToken token)
    {
        var id = NewId();
        var directory = Path.Combine(_paths.UploadsDirectory, id);
        Directory.CreateDirectory(directory);

        var path = Path.Combine(directory, SafeName(fileName));

        await using (var file = File.Create(path))
            await content.CopyToAsync(file, token);

        return (id, path);
    }

    /// Запоминает проверенный пакет.
    public StoredPackage Register(string id, string owner, string fileName, string path,
        PackageExamination examination)
    {
        var stored = new StoredPackage(
            id, owner, fileName, path, new FileInfo(path).Length,
            DateTimeOffset.Now, examination);

        _packages[id] = stored;
        return stored;
    }

    public StoredPackage? Package(string id) => _packages.GetValueOrDefault(id);

    /// Пакеты пользователя, свежие сверху. Администратор видит все.
    public IReadOnlyList<StoredPackage> PackagesFor(string owner, bool all) =>
        _packages.Values
            .Where(p => all || p.Owner.Equals(owner, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(p => p.UploadedAt)
            .ToList();

    /// Куда класть результат преобразования.
    public (string Id, string Path) PrepareConversion(string fileName)
    {
        var id = NewId();
        var directory = Path.Combine(_paths.ConversionsDirectory, id);
        Directory.CreateDirectory(directory);
        return (id, Path.Combine(directory, SafeName(fileName)));
    }

    public StoredConversion RegisterConversion(string id, string packageId, string owner,
        string from, string to, string path, IReadOnlyList<string> warnings)
    {
        var stored = new StoredConversion(
            id, packageId, owner, from, to, Path.GetFileName(path), path,
            new FileInfo(path).Length, DateTimeOffset.Now, warnings);

        _conversions[id] = stored;
        return stored;
    }

    public StoredConversion? Conversion(string id) => _conversions.GetValueOrDefault(id);

    public IReadOnlyList<StoredConversion> ConversionsFor(string owner, bool all) =>
        _conversions.Values
            .Where(c => all || c.Owner.Equals(owner, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(c => c.CreatedAt)
            .ToList();

    private static string NewId() => Guid.NewGuid().ToString("N")[..16];

    /// Имя файла из запроса в путь не подставляется: берётся только имя
    /// без каталогов и без опасных символов.
    private static string SafeName(string fileName)
    {
        var name = Path.GetFileName(fileName);

        foreach (var c in Path.GetInvalidFileNameChars())
            name = name.Replace(c, '_');

        return name.Length == 0 ? "package.zip" : name;
    }
}
