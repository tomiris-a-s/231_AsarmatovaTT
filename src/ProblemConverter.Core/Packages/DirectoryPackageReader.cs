// Конвертер пакетов задач. Задание 2.

namespace ProblemConverter.Packages;

/// Пакет, лежащий в каталоге файловой системы.
public sealed class DirectoryPackageReader : PackageReaderBase
{
    private const char Backslash = '\\';

    private readonly string _root;
    private List<string>? _files;

    public DirectoryPackageReader(string root) => _root = root;

    public override string Description => $"каталог {_root}";

    public override IReadOnlyList<string> Files => _files ??=
        Directory.EnumerateFiles(_root, "*", SearchOption.AllDirectories)
                 .Select(f => Path.GetRelativePath(_root, f).Replace(Backslash, '/'))
                 .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
                 .ToList();

    public override byte[] ReadBytes(string path)
    {
        var full = Path.Combine(_root, path.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(full))
            throw new InvalidDataException($"Файл не найден в пакете: {path}");
        return File.ReadAllBytes(full);
    }
}
