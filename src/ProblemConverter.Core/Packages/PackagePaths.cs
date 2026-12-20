// Конвертер пакетов задач. Задание 2.

using ProblemConverter.Abstractions;
using ProblemConverter.Core;

namespace ProblemConverter.Packages;

/// Разрешение путей внутри пакета относительно файла описания.
/// Архив может содержать несколько задач (PCMS2.zip с каталогами dungeon и sample),
/// поэтому пути из описания ищутся сначала рядом с ним, и только потом в корне.
public sealed class PackagePaths
{
    private readonly IPackageReader _package;

    public PackagePaths(IPackageReader package, string descriptorPath)
    {
        _package = package;
        Descriptor = descriptorPath;
        Directory = descriptorPath.Contains('/')
            ? descriptorPath[..(descriptorPath.LastIndexOf('/') + 1)]
            : "";
    }

    /// Путь файла описания в пакете.
    public string Descriptor { get; }

    /// Каталог задачи внутри пакета («» — корень), с завершающим «/».
    public string Directory { get; }

    /// Путь из описания → фактический путь в пакете или null.
    /// Порядок поиска: рядом с описанием, в корне пакета, по имени файла.
    /// <param name="searchByName">
    /// Искать файл по одному имени, если по пути он не найден.
    /// Для тестов это выключается: в архиве с несколькими задачами
    /// можно случайно подобрать файл чужой задачи.
    /// </param>
    public string? Resolve(string? path, bool searchByName = true)
    {
        if (path is not { Length: > 0 }) return null;

        var clean = path.Replace("\\", "/").TrimStart('.', '/');

        foreach (var candidate in new[] { Directory + clean, clean })
            if (_package.Exists(candidate))
                return candidate;

        return searchByName ? _package.Find(clean.Split('/').Last()) : null;
    }

    /// Содержимое файла, указанного в описании, или null, если его нет в пакете.
    public IFileContent? File(string? path, bool searchByName = true) =>
        Resolve(path, searchByName) is { } found ? new PackageFileContent(_package, found) : null;

    /// Вспомогательный файл задачи или null, если его нет в пакете.
    /// Путь из описания запоминается: при конвертации в тот же формат
    /// файл кладётся туда же, и ссылки в описании остаются верными.
    public ResourceFile? Resource(string? path, string? tag = null, string? sourceType = null) =>
        File(path) is { } content
            ? new ResourceFile(content.FileName, content, tag, sourceType)
            {
                SourcePath = Normalize(path)
            }
            : null;

    private static string? Normalize(string? path) =>
        path is { Length: > 0 } ? path.Replace("\\", "/").TrimStart('.', '/') : null;
}
