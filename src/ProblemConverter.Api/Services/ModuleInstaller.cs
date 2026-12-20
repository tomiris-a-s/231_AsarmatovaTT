//Асарматова Томирис, ЕПИ-2-23.  Конвертер пакетов задач. Задание 3.

using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using ProblemConverter.Plugins;

namespace ProblemConverter.Api.Services;

/// Итог установки модуля.
/// <param name="Installed">Модуль принят.</param>
/// <param name="Error">Почему не принят.</param>
/// <param name="FileName">Имя файла в папке модулей.</param>
/// <param name="AddedPlugins">Какие модули появились в приложении.</param>
public sealed record ModuleInstallResult(
    bool Installed,
    string? Error,
    string? FileName,
    IReadOnlyList<LoadedPlugin> AddedPlugins)
{
    public static ModuleInstallResult Fail(string error) =>
        new(false, error, null, Array.Empty<LoadedPlugin>());
}

/// Установка модулей преобразования через веб-приложение:
/// файл кладётся в папку модулей, после чего список перечитывается.
public sealed class ModuleInstaller
{
    private readonly AppPaths _paths;
    private readonly PluginCatalog _catalog;
    private readonly ILogger<ModuleInstaller> _logger;

    public ModuleInstaller(AppPaths paths, PluginCatalog catalog, ILogger<ModuleInstaller> logger)
    {
        _paths = paths;
        _catalog = catalog;
        _logger = logger;
    }

    public async Task<ModuleInstallResult> InstallAsync(string fileName, Stream content,
        CancellationToken token)
    {
        var name = Path.GetFileName(fileName);

        if (!name.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            return ModuleInstallResult.Fail("Модуль должен быть файлом .dll");

        foreach (var c in Path.GetInvalidFileNameChars())
            if (name.Contains(c))
                return ModuleInstallResult.Fail("Недопустимое имя файла модуля");

        var before = _catalog.Plugins.Select(p => p.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var target = Path.Combine(_paths.PluginsDirectory, name);

        // Сначала во временный файл: если сборка окажется негодной,
        // папка модулей не испортится.
        var staging = Path.Combine(Path.GetTempPath(), $"module-{Guid.NewGuid():N}.dll");

        try
        {
            await using (var file = File.Create(staging))
                await content.CopyToAsync(file, token);

            if (Validate(staging) is { } error)
                return ModuleInstallResult.Fail(error);

            if (File.Exists(target))
                return ModuleInstallResult.Fail(
                    $"Модуль {name} уже установлен. Остановите приложение и замените файл вручную: " +
                    "загруженная сборка остаётся занятой до перезапуска.");

            File.Copy(staging, target);
        }
        catch (IOException e)
        {
            return ModuleInstallResult.Fail($"Не удалось сохранить модуль: {e.Message}");
        }
        finally
        {
            try { if (File.Exists(staging)) File.Delete(staging); }
            catch (IOException) { /* временный файл удалится уборкой системы */ }
        }

        _catalog.Refresh();

        var added = _catalog.Plugins.Where(p => !before.Contains(p.Name)).ToList();

        if (added.Count == 0)
        {
            _logger.LogWarning("Файл {File} принят, но новых модулей не добавилось", name);

            return new ModuleInstallResult(true,
                "Файл сохранён, но новых модулей преобразования в нём не нашлось.",
                name, added);
        }

        _logger.LogInformation("Установлен модуль {File}: {Plugins}", name,
            string.Join(", ", added.Select(p => p.Name)));

        return new ModuleInstallResult(true, null, name, added);
    }

    /// Проверяет, что в файле есть модуль преобразования. Сборка читается
    /// как данные, без выполнения кода и без загрузки: иначе файл оказался бы
    /// занят и негодную сборку нельзя было бы удалить.
    private static string? Validate(string file)
    {
        try
        {
            using var stream = File.OpenRead(file);
            using var reader = new PEReader(stream);

            if (!reader.HasMetadata)
                return "Файл не является сборкой .NET";

            var metadata = reader.GetMetadataReader();

            var hasPublicType = metadata.TypeDefinitions
                .Select(metadata.GetTypeDefinition)
                .Any(type => (type.Attributes & TypeAttributes.VisibilityMask) == TypeAttributes.Public);

            if (!hasPublicType) return "В сборке нет открытых типов";

            if (!ImplementsPluginContract(metadata))
                return $"Это сборка .NET, но модуля преобразования в ней нет: " +
                       $"нужен открытый класс, реализующий {nameof(IConversionPlugin)}";

            return null;
        }
        catch (Exception e) when (e is BadImageFormatException or IOException)
        {
            return $"Файл не читается как сборка .NET: {e.Message}";
        }
    }

    /// Есть ли в сборке тип, реализующий контракт модуля.
    private static bool ImplementsPluginContract(MetadataReader metadata) =>
        metadata.TypeDefinitions
            .Select(metadata.GetTypeDefinition)
            .SelectMany(type => type.GetInterfaceImplementations())
            .Select(metadata.GetInterfaceImplementation)
            .Any(implementation => IsPluginContract(metadata, implementation.Interface));

    /// Имя интерфейса по ссылке на него в метаданных.
    private static bool IsPluginContract(MetadataReader metadata, EntityHandle handle) =>
        handle.Kind switch
        {
            HandleKind.TypeReference =>
                metadata.GetString(metadata.GetTypeReference((TypeReferenceHandle)handle).Name)
                == nameof(IConversionPlugin),

            HandleKind.TypeDefinition =>
                metadata.GetString(metadata.GetTypeDefinition((TypeDefinitionHandle)handle).Name)
                == nameof(IConversionPlugin),

            _ => false
        };
}
