// Конвертер пакетов задач. Задание 2.

using System.IO.Compression;

namespace ProblemConverter.Packages;

/// Пакет-ZIP, читаемый без распаковки на диск.
public sealed class ZipPackageReader : PackageReaderBase
{
    private const char Backslash = '\\';

    private readonly ZipArchive _archive;
    private readonly string _path;
    private readonly string _prefix;
    private List<string>? _files;

    public ZipPackageReader(string path) : this(path, ZipFile.OpenRead(path), "") { }

    private ZipPackageReader(string path, ZipArchive archive, string prefix)
    {
        _path = path;
        _archive = archive;
        _prefix = prefix;
    }

    public override string Description =>
        _prefix.Length == 0 ? $"архив {_path}" : $"архив {_path} (каталог {_prefix.TrimEnd('/')})";

    public override IReadOnlyList<string> Files => _files ??= _archive.Entries
        .Where(e => e.FullName.Length > 0 && !e.FullName.EndsWith('/'))
        .Select(e => e.FullName.Replace(Backslash, '/'))
        .Where(n => n.StartsWith(_prefix, StringComparison.OrdinalIgnoreCase))
        .Select(n => n[_prefix.Length..])
        .Where(n => n.Length > 0)
        .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
        .ToList();

    public override byte[] ReadBytes(string path)
    {
        var full = _prefix + path;
        var entry = _archive.Entries.FirstOrDefault(e =>
                        e.FullName.Replace(Backslash, '/').Equals(full, StringComparison.OrdinalIgnoreCase))
                    ?? throw new InvalidDataException($"Файл не найден в архиве: {path}");

        using var stream = entry.Open();
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return buffer.ToArray();
    }

    /// Тот же архив, но «корнем» считается вложенный каталог.
    public ZipPackageReader WithRoot(string innerDirectory) =>
        new(_path, _archive, _prefix + innerDirectory.Trim('/') + "/");

    public override void Dispose() => _archive.Dispose();
}
