//Асарматова Томирис, ЕПИ-2-23.  Конвертер пакетов задач. Задание 3.

using Microsoft.AspNetCore.Mvc;
using ProblemConverter.Api.Auth;
using ProblemConverter.Api.Contracts;

namespace ProblemConverter.Api.Controllers;

/// Общая часть обработчиков: текущий пользователь и единый вид ошибки.
[ApiController]
[Route("api")]
public abstract class ApiControllerBase : ControllerBase
{
    private readonly UserStore _users;

    protected ApiControllerBase(UserStore users) => _users = users;

    /// Пользователь, от имени которого пришёл запрос.
    /// Обработчики вызываются после проверки маркера, поэтому он есть.
    protected User CurrentUser =>
        _users.Find(User.Identity?.Name ?? "")
        ?? throw new InvalidOperationException("Запрос без пользователя дошёл до обработчика");

    protected ObjectResult Problem(int status, string error) =>
        StatusCode(status, new ErrorDto(error));

    protected ObjectResult BadInput(string error) => Problem(StatusCodes.Status400BadRequest, error);

    protected ObjectResult NotFoundError(string error) => Problem(StatusCodes.Status404NotFound, error);

    protected ObjectResult ForbiddenError(string error) => Problem(StatusCodes.Status403Forbidden, error);
}
