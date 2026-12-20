//Асарматова Томирис, ЕПИ-2-23.  Конвертер пакетов задач. Задание 3.

namespace ProblemConverter.Plugins;

/// Модуль, загруженный в приложение, вместе со сведениями о его происхождении.
/// <param name="Plugin">Сам модуль.</param>
/// <param name="FileName">Имя файла сборки в папке плагинов.</param>
/// <param name="LoadedAt">Когда модуль был загружен.</param>
public sealed record LoadedPlugin(IConversionPlugin Plugin, string FileName, DateTimeOffset LoadedAt)
{
    public string Name => Plugin.Name;
    public string Version => Plugin.Version;
    public string Description => Plugin.Description;

    /// Форматы, которые модуль читает.
    public IReadOnlyList<string> ReadableFormats { get; } =
        Plugin.Readers.Select(r => r.Format).ToList();

    /// Форматы, которые модуль записывает.
    public IReadOnlyList<string> WritableFormats { get; } =
        Plugin.Writers.Select(w => w.Format).ToList();
}

/// Модуль, который загрузить не удалось. Такие тоже показываются
/// администратору: молча пропадающий файл хуже видимой ошибки.
/// <param name="FileName">Имя файла сборки.</param>
/// <param name="Error">Почему модуль не загрузился.</param>
public sealed record FailedPlugin(string FileName, string Error);

/// Итог просмотра папки плагинов.
/// <param name="Plugins">Загруженные модули.</param>
/// <param name="Failed">Файлы, которые не удалось загрузить.</param>
public sealed record PluginScanResult(
    IReadOnlyList<LoadedPlugin> Plugins,
    IReadOnlyList<FailedPlugin> Failed);
