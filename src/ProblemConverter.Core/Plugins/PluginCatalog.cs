//Асарматова Томирис, ЕПИ-2-23.  Конвертер пакетов задач. Задание 3.

using ProblemConverter.Formats;

namespace ProblemConverter.Plugins;

/// Откуда взялся формат: какой модуль его предоставляет.
/// <param name="Format">Имя формата.</param>
/// <param name="CanRead">Модуль умеет читать такие пакеты.</param>
/// <param name="CanWrite">Модуль умеет записывать такие пакеты.</param>
/// <param name="PluginName">Имя модуля.</param>
public sealed record FormatSource(string Format, bool CanRead, bool CanWrite, string PluginName);

/// Текущий состав модулей приложения и собранный из них набор форматов.
/// Пересматривает папку плагинов по требованию, поэтому новый модуль
/// появляется в приложении без перезапуска.
public sealed class PluginCatalog
{
    private readonly PluginLoader _loader;
    private readonly object _lock = new();

    private PluginScanResult _scan = new(Array.Empty<LoadedPlugin>(), Array.Empty<FailedPlugin>());
    private FormatRegistry _registry = FormatRegistry.Empty;
    private IReadOnlyList<FormatSource> _formats = Array.Empty<FormatSource>();

    public PluginCatalog(PluginLoader loader)
    {
        _loader = loader;
        Refresh();
    }

    /// Папка, в которой лежат модули.
    public string Directory => _loader.Directory;

    public FormatRegistry Registry { get { lock (_lock) return _registry; } }

    public IReadOnlyList<LoadedPlugin> Plugins { get { lock (_lock) return _scan.Plugins; } }

    public IReadOnlyList<FailedPlugin> Failed { get { lock (_lock) return _scan.Failed; } }

    /// Форматы с указанием модуля, который их даёт.
    public IReadOnlyList<FormatSource> Formats { get { lock (_lock) return _formats; } }

    /// Пары «из формата в формат», которые приложение умеет выполнять.
    public IEnumerable<(string From, string To)> ConversionPairs()
    {
        var registry = Registry;

        foreach (var from in registry.ReadableFormats)
        foreach (var to in registry.WritableFormats)
            yield return (from, to);
    }

    /// Заново просматривает папку и пересобирает набор форматов.
    public PluginScanResult Refresh()
    {
        var scan = _loader.Scan();

        var registry = new FormatRegistry(
            scan.Plugins.SelectMany(p => p.Plugin.Readers),
            scan.Plugins.SelectMany(p => p.Plugin.Writers));

        var formats = BuildFormatList(scan);

        lock (_lock)
        {
            _scan = scan;
            _registry = registry;
            _formats = formats;
        }

        return scan;
    }

    private static List<FormatSource> BuildFormatList(PluginScanResult scan)
    {
        var byFormat = new Dictionary<string, FormatSource>(StringComparer.OrdinalIgnoreCase);

        foreach (var plugin in scan.Plugins)
        {
            foreach (var format in plugin.ReadableFormats)
                Merge(format, canRead: true, canWrite: false, plugin.Name);

            foreach (var format in plugin.WritableFormats)
                Merge(format, canRead: false, canWrite: true, plugin.Name);
        }

        return byFormat.Values.OrderBy(f => f.Format, StringComparer.OrdinalIgnoreCase).ToList();

        void Merge(string format, bool canRead, bool canWrite, string pluginName)
        {
            byFormat[format] = byFormat.TryGetValue(format, out var existing)
                ? existing with
                {
                    CanRead = existing.CanRead || canRead,
                    CanWrite = existing.CanWrite || canWrite
                }
                : new FormatSource(format, canRead, canWrite, pluginName);
        }
    }
}
