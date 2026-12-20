//Асарматова Томирис, ЕПИ-2-23.  Конвертер пакетов задач. Задание 3.

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProblemConverter.Api.Auth;
using ProblemConverter.Api.Contracts;
using ProblemConverter.Api.Services;

namespace ProblemConverter.Api.Controllers;

/// Готовые результаты преобразования и их скачивание.
[Route("api/conversions")]
[Authorize]
public sealed class ConversionsController : ApiControllerBase
{
    private readonly PackageStore _packages;

    public ConversionsController(UserStore users, PackageStore packages) : base(users) =>
        _packages = packages;

    [HttpGet]
    public ActionResult<IReadOnlyList<ConversionDto>> List()
    {
        var user = CurrentUser;

        return Ok(_packages.ConversionsFor(user.UserName, user.IsAdmin)
            .Select(ConversionDto.Of)
            .ToList());
    }

    /// Скачать преобразованный пакет.
    [HttpGet("{id}/download")]
    public IActionResult Download(string id)
    {
        if (Find(id) is not { } conversion)
            return NotFoundError("Результат не найден");

        if (!System.IO.File.Exists(conversion.Path))
            return NotFoundError("Файл результата не найден на диске");

        var stream = System.IO.File.OpenRead(conversion.Path);
        return File(stream, "application/zip", conversion.FileName);
    }

    private StoredConversion? Find(string id)
    {
        var user = CurrentUser;
        var conversion = _packages.Conversion(id);

        if (conversion is null) return null;

        return user.IsAdmin || conversion.Owner.Equals(user.UserName, StringComparison.OrdinalIgnoreCase)
            ? conversion
            : null;
    }
}
