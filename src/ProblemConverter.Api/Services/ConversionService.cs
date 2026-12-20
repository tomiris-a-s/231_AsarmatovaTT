//Асарматова Томирис, ЕПИ-2-23.  Конвертер пакетов задач. Задание 3.

using ProblemConverter.Abstractions;
using ProblemConverter.Api.Auth;
using ProblemConverter.Conversion;
using ProblemConverter.Plugins;

namespace ProblemConverter.Api.Services;

/// Чем закончилась попытка преобразования.
public enum ConversionOutcome
{
    Done,

    /// Пакета с таким идентификатором нет или он чужой.
    PackageNotFound,

    /// Пакет не прошёл проверку при загрузке.
    PackageInvalid,

    /// Нет модуля, умеющего записывать такой формат.
    FormatNotSupported,

    /// Пользователю не выдано право на это направление.
    Forbidden,

    /// Преобразование не удалось выполнить.
    Failed
}

/// Итог преобразования.
/// <param name="Outcome">Чем закончилось.</param>
/// <param name="Conversion">Готовый архив, если всё получилось.</param>
/// <param name="Error">Пояснение, если нет.</param>
/// <param name="Messages">Ход работы конвертера.</param>
public sealed record ConversionResult(
    ConversionOutcome Outcome,
    StoredConversion? Conversion,
    string? Error,
    IReadOnlyList<string> Messages)
{
    public static ConversionResult Fail(ConversionOutcome outcome, string error) =>
        new(outcome, null, error, Array.Empty<string>());
}

/// Преобразование загруженного пакета с проверкой прав пользователя.
public sealed class ConversionService
{
    private readonly PluginCatalog _catalog;
    private readonly PackageStore _packages;
    private readonly IPackageStorage _storage;
    private readonly ILogger<ConversionService> _logger;

    public ConversionService(PluginCatalog catalog, PackageStore packages,
        IPackageStorage storage, ILogger<ConversionService> logger)
    {
        _catalog = catalog;
        _packages = packages;
        _storage = storage;
        _logger = logger;
    }

    public ConversionResult Convert(User user, string packageId, string targetFormat)
    {
        var package = _packages.Package(packageId);

        if (package is null)
            return ConversionResult.Fail(ConversionOutcome.PackageNotFound, "Пакет не найден.");

        if (!user.IsAdmin && !package.Owner.Equals(user.UserName, StringComparison.OrdinalIgnoreCase))
            return ConversionResult.Fail(ConversionOutcome.PackageNotFound, "Пакет не найден.");

        if (!package.Examination.IsValid || package.Examination.Format is not { } fromFormat)
            return ConversionResult.Fail(ConversionOutcome.PackageInvalid,
                "Пакет не прошёл проверку при загрузке, преобразовывать нечего.");

        var registry = _catalog.Registry;

        if (registry.Writer(targetFormat) is not { } writer)
            return ConversionResult.Fail(ConversionOutcome.FormatNotSupported,
                $"Нет модуля, записывающего формат {targetFormat}.");

        if (!user.CanConvert(fromFormat, writer.Format))
            return ConversionResult.Fail(ConversionOutcome.Forbidden,
                $"Нет права на преобразование {fromFormat} → {writer.Format}. " +
                "Права выдаёт администратор.");

        var name = ResultName(package, writer.Format);
        var (id, path) = _packages.PrepareConversion(name);
        var log = new CollectingLog();

        try
        {
            var converter = new PackageConverter(registry, _storage, log);
            var request = new ConversionRequest(fromFormat, writer.Format, package.Path, path);
            var result = converter.Convert(request);

            var stored = _packages.RegisterConversion(
                id, package.Id, package.Owner, result.SourceFormat, result.TargetFormat,
                path, result.Warnings.ToList());

            return new ConversionResult(ConversionOutcome.Done, stored, null, log.Messages);
        }
        catch (Exception e) when (e is IOException or InvalidDataException
                                    or System.Xml.XmlException or InvalidOperationException
                                    or NotSupportedException or ArgumentException
                                    or FormatException or UnauthorizedAccessException)
        {
            _logger.LogWarning(e, "Преобразование {Package} в {Format} не удалось",
                package.Id, targetFormat);

            return new ConversionResult(ConversionOutcome.Failed,
                null, $"Преобразование не удалось: {e.Message}", log.Messages);
        }
    }

    /// Имя готового архива: короткое имя задачи и формат получателя.
    private static string ResultName(StoredPackage package, string format)
    {
        var stem = package.Examination.Summary?.ShortName;

        if (string.IsNullOrWhiteSpace(stem))
            stem = Path.GetFileNameWithoutExtension(package.FileName);

        if (string.IsNullOrWhiteSpace(stem)) stem = "package";

        return $"{stem}-{format.ToLowerInvariant()}.zip";
    }
}
