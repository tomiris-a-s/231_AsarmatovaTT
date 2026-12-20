// Конвертер пакетов задач. Задание 2.

using ProblemConverter.Abstractions;
using ProblemConverter.Core;

namespace ProblemConverter.Conversion;

/// Перенос вспомогательных файлов (чекер, решения, условие) в целевой пакет
/// с разрешением конфликтов имён. Общий код для всех писателей.
public sealed class ResourceCopier
{
    private readonly IPackageWriter _package;
    private readonly bool _keepLayout;
    private readonly HashSet<string> _used = new(StringComparer.OrdinalIgnoreCase);

    /// Куда уже перенесён файл с таким путём в источнике. Один и тот же файл
    /// бывает объявлен дважды (валидатор и он же в списке программ), и копия
    /// рядом с оригиналом не нужна.
    private readonly Dictionary<string, string> _bySource = new(StringComparer.OrdinalIgnoreCase);

    /// <param name="keepLayout">
    /// true — класть файлы по их путям из пакета-источника. Так делается при
    /// конвертации в тот же формат: ссылки в описании остаются верными.
    /// </param>
    public ResourceCopier(IPackageWriter package, bool keepLayout = false)
    {
        _package = package;
        _keepLayout = keepLayout;
    }

    /// Копирует файл в каталог целевого пакета.
    /// <param name="resource">Что копировать; null — ничего не делать.</param>
    /// <param name="directory">Каталог в целевом пакете ("" — корень).</param>
    /// <param name="fileName">Имя файла; null — сохранить исходное.</param>
    /// <returns>Путь в целевом пакете или null.</returns>
    public string? Copy(ResourceFile? resource, string directory = "", string? fileName = null)
    {
        if (resource is null) return null;

        var path = _keepLayout && fileName is null && IsSafe(resource.SourcePath)
            ? resource.SourcePath!
            : Combine(directory, fileName ?? resource.FileName);

        // Файл только объявлен в источнике — переносим ссылку, копировать нечего.
        if (!resource.IsAvailable) return path;

        // Имя задано явно — значит оно нужно писателю именно такое,
        // и повторный перенос под другим именем оправдан.
        var key = fileName is null ? resource.SourcePath : null;

        if (key is { Length: > 0 } && _bySource.TryGetValue(key, out var already))
            return already;

        if (!_used.Add(path))
        {
            if (_keepLayout) return path;
            path = Unique(path);
        }

        _package.WriteBytes(path, resource.Content.Read());

        if (key is { Length: > 0 }) _bySource[key] = path;

        return path;
    }

    /// Путь из источника годится, если он относительный и не выходит за пакет.
    private static bool IsSafe(string? path) =>
        path is { Length: > 0 } &&
        !path.StartsWith('/') &&
        !path.Contains("..") &&
        !Path.IsPathRooted(path);

    /// Копирует набор файлов в каталог целевого пакета.
    public List<string> CopyAll(IEnumerable<ResourceFile> resources, string directory = "") =>
        resources.Select(r => Copy(r, directory)).Where(p => p is not null).Select(p => p!).ToList();

    /// Записывает текстовый файл (отчёт, readme) с уникальным именем.
    public string WriteText(string path, string text)
    {
        var name = Unique(path);
        _package.WriteText(name, text);
        return name;
    }

    private static string Combine(string directory, string fileName)
    {
        var clean = fileName.Replace('\\', '/').Split('/').Last();
        if (clean.Length == 0) clean = "file";
        return directory.Length == 0 ? clean : directory.TrimEnd('/') + "/" + clean;
    }

    /// Свободное имя: сначала пробуется само имя, и только при совпадении
    /// к нему добавляется номер — check.cpp → check_2.cpp.
    private string Unique(string path)
    {
        if (_used.Add(path)) return path;

        var dot = path.LastIndexOf('.');
        var slash = path.LastIndexOf('/');
        var stem = dot > slash ? path[..dot] : path;
        var extension = dot > slash ? path[dot..] : "";

        for (var i = 2; ; i++)
        {
            var candidate = $"{stem}_{i}{extension}";
            if (_used.Add(candidate)) return candidate;
        }
    }
}
