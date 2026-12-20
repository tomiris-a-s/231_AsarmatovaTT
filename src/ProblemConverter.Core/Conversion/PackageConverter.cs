// Конвертер пакетов задач. Задание 2.

using ProblemConverter.Abstractions;
using ProblemConverter.Core;
using ProblemConverter.Formats;

namespace ProblemConverter.Conversion;

/// Что и куда конвертировать.
/// <param name="SourceFormat">Формат источника или null для автоопределения.</param>
/// <param name="TargetFormat">Формат получателя.</param>
/// <param name="SourcePath">Путь к пакету-источнику (ZIP или каталог).</param>
/// <param name="TargetPath">Путь к пакету-получателю (ZIP или каталог).</param>
public sealed record ConversionRequest(
    string? SourceFormat,
    string TargetFormat,
    string SourcePath,
    string TargetPath);

/// Результат конвертации.
/// <param name="Problem">Разобранная задача.</param>
/// <param name="SourceFormat">Фактический формат источника.</param>
/// <param name="TargetFormat">Формат получателя.</param>
/// <param name="Warnings">Замечания о потерях при переносе.</param>
public sealed record ConversionResult(
    Problem Problem,
    string SourceFormat,
    string TargetFormat,
    IReadOnlyList<string> Warnings);

/// Сценарий конвертации: прочитать пакет одним форматом, записать другим.
/// Не знает ни одного конкретного формата — работает через реестр и интерфейсы.
public sealed class PackageConverter
{
    private readonly FormatRegistry _registry;
    private readonly IPackageStorage _storage;
    private readonly ILog _log;

    public PackageConverter(FormatRegistry registry, IPackageStorage storage, ILog log)
    {
        _registry = registry;
        _storage = storage;
        _log = log;
    }

    public ConversionResult Convert(ConversionRequest request)
    {
        var writer = _registry.Writer(request.TargetFormat)
                     ?? throw new NotSupportedException(
                         $"Запись в формат {request.TargetFormat} не поддерживается. " +
                         $"Доступны: {string.Join(", ", _registry.WritableFormats)}");

        // Пути на сервере в журнал не пишутся: он попадает в отчёт внутри
        // пакета, который скачивает пользователь.
        using var source = _storage.Open(request.SourcePath);

        var reader = SelectReader(request.SourceFormat, source);
        _log.Info($"Формат источника: {reader.Format}");

        var problem = reader.Read(source, _log);
        _log.Info($"Прочитано: тестов {problem.Tests.Count}, групп {problem.Groups.Count}");

        using var target = _storage.Create(request.TargetPath);
        _log.Info($"Формат получателя: {writer.Format}");

        writer.Write(problem, target, _log);

        // Конвертация в тот же формат не должна ничего терять: файлы пакета,
        // которым не нашлось места в описании (скрипты сборки, исходники
        // условия), переносятся как есть.
        if (reader.Format == writer.Format) CarryRemaining(source, target, problem.SourceDirectory);

        // Отчёт пишется последним: в нём учтены все замечания читателя и писателя.
        target.WriteText(ConversionReport.FileName,
            ConversionReport.Build(problem, writer.Format, _log));

        return new ConversionResult(problem, reader.Format, writer.Format, _log.Warnings);
    }

    /// Переносит файлы источника, которых ещё нет в целевом пакете.
    /// Берутся только файлы каталога нужной задачи: в архиве их может быть
    /// несколько, и чужие переносить нельзя.
    private void CarryRemaining(IPackageReader source, IPackageWriter target, string directory)
    {
        var written = new HashSet<string>(target.Written, StringComparer.OrdinalIgnoreCase);
        var carried = 0;

        foreach (var path in source.Files)
        {
            if (!path.StartsWith(directory, StringComparison.OrdinalIgnoreCase)) continue;

            var relative = path[directory.Length..];
            if (relative.Length == 0 || written.Contains(relative)) continue;
            if (relative.Equals(ConversionReport.FileName, StringComparison.OrdinalIgnoreCase)) continue;

            target.WriteBytes(relative, source.ReadBytes(path));
            carried++;
        }

        if (carried > 0)
            _log.Info($"перенесено без изменений ещё файлов: {carried} " +
                      "(формат получателя совпадает с форматом источника)");
    }

    private IProblemReader SelectReader(string? format, IPackageReader package)
    {
        if (format is null || format.Equals("auto", StringComparison.OrdinalIgnoreCase))
            return _registry.Detect(package)
                   ?? throw new InvalidDataException(
                       "Не удалось определить формат пакета. Укажите его явно: " +
                       string.Join(", ", _registry.ReadableFormats));

        var reader = _registry.Reader(format)
                     ?? throw new NotSupportedException(
                         $"Чтение формата {format} не поддерживается. " +
                         $"Доступны: {string.Join(", ", _registry.ReadableFormats)}, auto");

        if (!reader.CanRead(package))
            _log.Warn($"пакет не похож на формат {reader.Format}, " +
                      "разбор выполняется по указанию пользователя");

        return reader;
    }
}
