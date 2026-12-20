//Асарматова Томирис, ЕПИ-2-23.  Конвертер пакетов задач. Задание 3.

using ProblemConverter.Plugins;

namespace ProblemConverter.Api.Services;

/// Следит за папкой модулей: положенный в неё файл подхватывается сам,
/// без перезапуска и без нажатия «Перечитать папку».
///
/// Отдельная служба, а не часть каталога модулей: каталог отвечает за состав
/// форматов, а эта служба — только за то, когда его пересобрать.
public sealed class PluginFolderWatcher : BackgroundService
{
    /// Копирование файла порождает несколько событий подряд, а большой файл
    /// какое-то время дописывается. Поэтому папка перечитывается не сразу,
    /// а когда события затихли.
    private static readonly TimeSpan Quiet = TimeSpan.FromSeconds(2);

    private readonly PluginCatalog _catalog;
    private readonly AppPaths _paths;
    private readonly ILogger<PluginFolderWatcher> _logger;

    private readonly SemaphoreSlim _changed = new(0);
    private FileSystemWatcher? _watcher;

    public PluginFolderWatcher(PluginCatalog catalog, AppPaths paths,
        ILogger<PluginFolderWatcher> logger)
    {
        _catalog = catalog;
        _paths = paths;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            _watcher = new FileSystemWatcher(_paths.PluginsDirectory, "*.dll")
            {
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite
                               | NotifyFilters.Size | NotifyFilters.CreationTime,
                EnableRaisingEvents = true
            };

            _watcher.Created += OnChanged;
            _watcher.Changed += OnChanged;
            _watcher.Deleted += OnChanged;
            _watcher.Renamed += OnChanged;

            _logger.LogInformation("Слежение за папкой модулей включено: {Directory}",
                _paths.PluginsDirectory);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException
                                    or ArgumentException)
        {
            // Без слежения приложение работает: остаётся кнопка «Перечитать папку».
            _logger.LogWarning(e, "Не удалось включить слежение за папкой модулей");
            return;
        }

        await WatchAsync(stoppingToken);
    }

    private void OnChanged(object sender, FileSystemEventArgs e)
    {
        // Семафор только отмечает, что что-то поменялось: саму работу делает
        // фоновый цикл, чтобы не держать поток событий файловой системы.
        if (_changed.CurrentCount == 0) _changed.Release();
    }

    private async Task WatchAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await _changed.WaitAsync(stoppingToken);

                // Ждём тишины: пока файлы продолжают меняться, перечитывать рано.
                while (await Quiet(stoppingToken)) { }

                var before = _catalog.Plugins.Count;
                var scan = _catalog.Refresh();

                if (scan.Plugins.Count != before)
                    _logger.LogInformation("Папка модулей изменилась: подключено {Count} " +
                                           "(было {Before})", scan.Plugins.Count, before);

                foreach (var failed in scan.Failed)
                    _logger.LogWarning("Модуль {File} не загружен: {Error}",
                        failed.FileName, failed.Error);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                _logger.LogWarning(e, "Не удалось перечитать папку модулей");
            }
        }

        async Task<bool> Quiet(CancellationToken token)
        {
            try
            {
                await Task.Delay(PluginFolderWatcher.Quiet, token);
            }
            catch (OperationCanceledException)
            {
                return false;
            }

            // Если за это время пришли новые события, ждём ещё.
            return await _changed.WaitAsync(TimeSpan.Zero, token);
        }
    }

    public override void Dispose()
    {
        _watcher?.Dispose();
        _changed.Dispose();
        base.Dispose();
    }
}
