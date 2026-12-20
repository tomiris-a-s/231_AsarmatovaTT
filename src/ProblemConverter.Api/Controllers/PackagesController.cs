//Асарматова Томирис, ЕПИ-2-23.  Конвертер пакетов задач. Задание 3.

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProblemConverter.Api.Auth;
using ProblemConverter.Api.Contracts;
using ProblemConverter.Api.Services;
using ProblemConverter.Inspection;
using ProblemConverter.Plugins;

namespace ProblemConverter.Api.Controllers;

/// Загрузка пакетов, сведения о них и запуск преобразования.
[Route("api/packages")]
[Authorize]
public sealed class PackagesController : ApiControllerBase
{
    private readonly PackageStore _packages;
    private readonly PackageInspector _inspector;
    private readonly PluginCatalog _catalog;
    private readonly ConversionService _conversions;
    private readonly ILogger<PackagesController> _logger;

    public PackagesController(UserStore users, PackageStore packages, PackageInspector inspector,
        PluginCatalog catalog, ConversionService conversions, ILogger<PackagesController> logger)
        : base(users)
    {
        _packages = packages;
        _inspector = inspector;
        _catalog = catalog;
        _conversions = conversions;
        _logger = logger;
    }

    /// Загрузить пакет. Формат можно указать явно или оставить пустым,
    /// тогда он определяется по содержимому. Пакет сразу проверяется.
    [HttpPost]
    public async Task<ActionResult<PackageDto>> Upload(IFormFile? file, [FromForm] string? format,
        CancellationToken token)
    {
        if (file is null || file.Length == 0)
            return BadInput("Выберите файл пакета");

        if (!file.FileName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
            return BadInput("Пакет должен быть ZIP-архивом");

        var user = CurrentUser;

        string id, path;
        await using (var content = file.OpenReadStream())
            (id, path) = await _packages.SaveUploadAsync(file.FileName, content, token);

        var examination = _inspector.Examine(_catalog.Registry, path, format);
        var stored = _packages.Register(id, user.UserName, file.FileName, path, examination);

        _logger.LogInformation("Загружен пакет {File} ({Size} байт) пользователем {User}: {Result}",
            file.FileName, stored.SizeBytes, user.UserName,
            examination.IsValid ? $"формат {examination.Format}" : "проверка не пройдена");

        return Ok(PackageDto.Of(stored));
    }

    /// Загруженные пакеты. Администратор видит все, пользователь — свои.
    [HttpGet]
    public ActionResult<IReadOnlyList<PackageDto>> List()
    {
        var user = CurrentUser;
        return Ok(_packages.PackagesFor(user.UserName, user.IsAdmin).Select(PackageDto.Of).ToList());
    }

    [HttpGet("{id}")]
    public ActionResult<PackageDto> Get(string id) =>
        Find(id) is { } package ? Ok(PackageDto.Of(package)) : NotFoundError("Пакет не найден");

    /// Во что можно преобразовать этот пакет и что из этого разрешено
    /// текущему пользователю.
    [HttpGet("{id}/targets")]
    public ActionResult<IReadOnlyList<TargetDto>> Targets(string id)
    {
        if (Find(id) is not { } package) return NotFoundError("Пакет не найден");

        if (!package.Examination.IsValid || package.Examination.Format is not { } from)
            return Ok(Array.Empty<TargetDto>());

        var user = CurrentUser;

        var targets = _catalog.Registry.WritableFormats
            .Select(to => user.CanConvert(from, to)
                ? new TargetDto(to, true, null)
                : new TargetDto(to, false, $"нет права на {from} → {to}"))
            .OrderBy(t => t.Format, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return Ok(targets);
    }

    /// Преобразовать пакет в выбранный формат.
    [HttpPost("{id}/convert")]
    public ActionResult<ConvertResponse> Convert(string id, [FromBody] ConvertRequest request)
    {
        var result = _conversions.Convert(CurrentUser, id, request.TargetFormat);

        return result.Outcome switch
        {
            ConversionOutcome.Done => Ok(new ConvertResponse(
                ConversionDto.Of(result.Conversion!), result.Messages)),

            ConversionOutcome.PackageNotFound => NotFoundError(result.Error!),
            ConversionOutcome.Forbidden => ForbiddenError(result.Error!),
            ConversionOutcome.PackageInvalid => BadInput(result.Error!),
            ConversionOutcome.FormatNotSupported => BadInput(result.Error!),
            _ => Problem(StatusCodes.Status500InternalServerError, result.Error!)
        };
    }

    /// Пакет, доступный текущему пользователю.
    private StoredPackage? Find(string id)
    {
        var user = CurrentUser;
        var package = _packages.Package(id);

        if (package is null) return null;

        return user.IsAdmin || package.Owner.Equals(user.UserName, StringComparison.OrdinalIgnoreCase)
            ? package
            : null;
    }
}
