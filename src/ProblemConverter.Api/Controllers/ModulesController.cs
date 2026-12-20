//Асарматова Томирис, ЕПИ-2-23.  Конвертер пакетов задач. Задание 3.

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProblemConverter.Api.Auth;
using ProblemConverter.Api.Contracts;
using ProblemConverter.Api.Services;
using ProblemConverter.Plugins;

namespace ProblemConverter.Api.Controllers;

/// Подключаемые модули преобразования: список, перечитывание папки
/// и установка нового модуля через веб-приложение.
[Route("api/modules")]
[Authorize]
public sealed class ModulesController : ApiControllerBase
{
    private readonly PluginCatalog _catalog;
    private readonly ModuleInstaller _installer;

    public ModulesController(UserStore users, PluginCatalog catalog, ModuleInstaller installer)
        : base(users)
    {
        _catalog = catalog;
        _installer = installer;
    }

    /// Что сейчас подключено. Видно всем, кто вошёл: из этого списка
    /// складывается меню форматов.
    [HttpGet]
    public ActionResult<ModulesDto> List() => Ok(Describe());

    /// Перечитать папку модулей. Так новый файл, положенный рядом
    /// с приложением, появляется в меню без перезапуска.
    [HttpPost("reload")]
    [Authorize(Roles = Roles.Admin)]
    public ActionResult<ModulesDto> Reload()
    {
        _catalog.Refresh();
        return Ok(Describe());
    }

    /// Установить модуль, загрузив сборку через веб-приложение.
    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    [RequestSizeLimit(64L * 1024 * 1024)]
    public async Task<ActionResult<ModulesDto>> Install(IFormFile? file, CancellationToken token)
    {
        if (file is null || file.Length == 0)
            return BadInput("Выберите файл модуля (.dll)");

        await using var content = file.OpenReadStream();
        var result = await _installer.InstallAsync(file.FileName, content, token);

        if (!result.Installed)
            return BadInput(result.Error ?? "Модуль не установлен");

        if (result.AddedPlugins.Count == 0)
            return BadInput(result.Error ?? "В файле нет модулей преобразования");

        return Ok(Describe());
    }

    private ModulesDto Describe() => new(
        _catalog.Directory,
        _catalog.Plugins.Select(ModuleDto.Of).ToList(),
        _catalog.Failed.Select(ModuleErrorDto.Of).ToList(),
        _catalog.Formats.Select(FormatDto.Of).ToList());
}
