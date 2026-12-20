//Асарматова Томирис, ЕПИ-2-23.  Конвертер пакетов задач. Задание 3.

using ProblemConverter.Api.Auth;
using ProblemConverter.Api.Services;
using ProblemConverter.Inspection;
using ProblemConverter.Plugins;

namespace ProblemConverter.Api.Contracts;

/// Право на преобразование в виде, удобном для передачи.
public sealed record RightDto(string From, string To)
{
    public static RightDto From_(ConversionRight right) => new(right.From, right.To);

    public ConversionRight ToRight() => new(From, To);
}

/// Учётная запись без пароля.
public sealed record UserDto(string UserName, string Role, IReadOnlyList<RightDto> Rights,
    DateTimeOffset CreatedAt)
{
    public static UserDto Of(User user) =>
        new(user.UserName, user.Role, user.Rights.Select(RightDto.From_).ToList(), user.CreatedAt);
}

/// Ответ на вход в приложение.
public sealed record LoginResponse(string Token, UserDto User);

/// Формат и модуль, который его даёт.
public sealed record FormatDto(string Format, bool CanRead, bool CanWrite, string Plugin)
{
    public static FormatDto Of(FormatSource source) =>
        new(source.Format, source.CanRead, source.CanWrite, source.PluginName);
}

/// Подключённый модуль преобразования.
public sealed record ModuleDto(
    string Name,
    string Version,
    string Description,
    string File,
    IReadOnlyList<string> Reads,
    IReadOnlyList<string> Writes,
    DateTimeOffset LoadedAt)
{
    public static ModuleDto Of(LoadedPlugin plugin) =>
        new(plugin.Name, plugin.Version, plugin.Description, plugin.FileName,
            plugin.ReadableFormats, plugin.WritableFormats, plugin.LoadedAt);
}

/// Файл в папке модулей, который загрузить не удалось.
public sealed record ModuleErrorDto(string File, string Error)
{
    public static ModuleErrorDto Of(FailedPlugin failed) => new(failed.FileName, failed.Error);
}

/// Состав модулей приложения.
public sealed record ModulesDto(
    string Directory,
    IReadOnlyList<ModuleDto> Modules,
    IReadOnlyList<ModuleErrorDto> Failed,
    IReadOnlyList<FormatDto> Formats);

/// Сведения о загруженном пакете.
public sealed record PackageDto(
    string Id,
    string FileName,
    long SizeBytes,
    string Owner,
    DateTimeOffset UploadedAt,
    bool IsValid,
    string? Format,
    IReadOnlyList<string> Errors,
    IReadOnlyList<string> Warnings,
    PackageSummary? Summary)
{
    public static PackageDto Of(StoredPackage package) =>
        new(package.Id, package.FileName, package.SizeBytes, package.Owner, package.UploadedAt,
            package.Examination.IsValid, package.Examination.Format,
            package.Examination.Errors, package.Examination.Warnings, package.Examination.Summary);
}

/// Возможное направление преобразования для конкретного пакета.
/// <param name="Format">Формат получателя.</param>
/// <param name="Allowed">Разрешено ли пользователю.</param>
/// <param name="Reason">Почему не разрешено.</param>
public sealed record TargetDto(string Format, bool Allowed, string? Reason);

/// Готовый к скачиванию результат.
public sealed record ConversionDto(
    string Id,
    string PackageId,
    string FromFormat,
    string ToFormat,
    string FileName,
    long SizeBytes,
    DateTimeOffset CreatedAt,
    IReadOnlyList<string> Warnings)
{
    public static ConversionDto Of(StoredConversion conversion) =>
        new(conversion.Id, conversion.PackageId, conversion.FromFormat, conversion.ToFormat,
            conversion.FileName, conversion.SizeBytes, conversion.CreatedAt, conversion.Warnings);
}

/// Ответ на запрос преобразования.
public sealed record ConvertResponse(ConversionDto Conversion, IReadOnlyList<string> Messages);

/// Единый вид ошибки для всех обработчиков.
public sealed record ErrorDto(string Error);
