// Конвертер пакетов задач. Задание 2.

using ProblemConverter.Abstractions;

namespace ProblemConverter.Packages;

/// Пакеты в файловой системе: ZIP-архив или каталог.
/// Вид хранилища выбирается по пути — расширение .zip означает архив.
public sealed class FileSystemPackageStorage : IPackageStorage
{
    private readonly bool _overwrite;

    /// <param name="overwrite">Разрешено ли перезаписывать существующий пакет-получатель.</param>
    public FileSystemPackageStorage(bool overwrite = true) => _overwrite = overwrite;

    /// Открывает пакет и «разворачивает» обёртку из одиночных каталогов
    /// (PCMS2.zip → PCMS2/dungeon).
    public IPackageReader Open(string path)
    {
        if (Directory.Exists(path))
            return new DirectoryPackageReader(Deepen(path));

        if (!File.Exists(path))
            throw new FileNotFoundException($"Пакет не найден: {path}");

        if (!path.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException(
                $"Поддерживаются ZIP-архивы и каталоги, а получено: {path}");

        return Unwrap(new ZipPackageReader(path));
    }

    public IPackageWriter Create(string path)
    {
        if (path.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
        {
            if (File.Exists(path))
            {
                if (!_overwrite) throw new IOException($"Файл уже существует: {path}");
                File.Delete(path);
            }
            return new ZipPackageWriter(path);
        }

        if (!_overwrite && Directory.Exists(path) && Directory.EnumerateFileSystemEntries(path).Any())
            throw new IOException($"Каталог уже существует и не пуст: {path}");

        return new DirectoryPackageWriter(path);
    }

    /// Спуск по цепочке каталогов, в каждом из которых нет файлов и ровно один подкаталог.
    private static string Deepen(string root)
    {
        while (Directory.GetFiles(root).Length == 0 &&
               Directory.GetDirectories(root) is { Length: 1 } single)
            root = single[0];
        return root;
    }

    /// То же для архива: пока все записи лежат в одном общем каталоге,
    /// корнем пакета считается этот каталог.
    private static IPackageReader Unwrap(ZipPackageReader zip)
    {
        while (true)
        {
            var roots = zip.Files
                .Select(f => f.Contains('/') ? f[..f.IndexOf('/')] : null)
                .Distinct()
                .ToList();

            if (roots.Count != 1 || roots[0] is not { } inner) return zip;
            zip = zip.WithRoot(inner);
        }
    }
}
