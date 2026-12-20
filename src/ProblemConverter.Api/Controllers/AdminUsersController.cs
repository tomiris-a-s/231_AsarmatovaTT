//Асарматова Томирис, ЕПИ-2-23.  Конвертер пакетов задач. Задание 3.

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProblemConverter.Api.Auth;
using ProblemConverter.Api.Contracts;

namespace ProblemConverter.Api.Controllers;

/// Работа администратора с учётными записями: регистрация пользователей
/// и выдача прав на конвертацию.
[Route("api/admin/users")]
[Authorize(Roles = Roles.Admin)]
public sealed class AdminUsersController : ApiControllerBase
{
    private readonly UserStore _users;
    private readonly SessionStore _sessions;
    private readonly ILogger<AdminUsersController> _logger;

    public AdminUsersController(UserStore users, SessionStore sessions,
        ILogger<AdminUsersController> logger) : base(users)
    {
        _users = users;
        _sessions = sessions;
        _logger = logger;
    }

    [HttpGet]
    public ActionResult<IReadOnlyList<UserDto>> List() =>
        Ok(_users.All().Select(UserDto.Of).ToList());

    /// Зарегистрировать нового пользователя.
    [HttpPost]
    public ActionResult<UserDto> Create([FromBody] CreateUserRequest request)
    {
        if (!Roles.IsKnown(request.Role))
            return BadInput($"Неизвестная роль {request.Role}");

        var user = _users.Add(request.UserName, request.Password, request.Role,
            request.Rights.Select(r => r.ToRight()));

        if (user is null)
            return Problem(StatusCodes.Status409Conflict,
                $"Пользователь {request.UserName} уже существует");

        _logger.LogInformation("Зарегистрирован пользователь {User} с ролью {Role}",
            user.UserName, user.Role);

        return Ok(UserDto.Of(user));
    }

    /// Заменить набор прав на конвертацию.
    [HttpPut("{userName}/rights")]
    public ActionResult<UserDto> SetRights(string userName, [FromBody] SetRightsRequest request)
    {
        var rights = request.Rights.Select(r => r.ToRight()).ToList();

        if (rights.Any(r => string.IsNullOrWhiteSpace(r.From) || string.IsNullOrWhiteSpace(r.To)))
            return BadInput("В праве должны быть указаны оба формата");

        var user = _users.SetRights(userName, rights);
        if (user is null) return NotFoundError("Пользователь не найден");

        _logger.LogInformation("Права пользователя {User}: {Rights}", userName,
            rights.Count == 0 ? "нет" : string.Join(", ", rights));

        return Ok(UserDto.Of(user));
    }

    [HttpPut("{userName}/role")]
    public ActionResult<UserDto> SetRole(string userName, [FromBody] SetRoleRequest request)
    {
        if (!Roles.IsKnown(request.Role))
            return BadInput($"Неизвестная роль {request.Role}");

        if (IsLastAdmin(userName) && request.Role != Roles.Admin)
            return BadInput("Это последний администратор, роль менять нельзя");

        var user = _users.SetRole(userName, request.Role);
        if (user is null) return NotFoundError("Пользователь не найден");

        // Роль поменялась — прежние маркеры больше не отражают права.
        _sessions.RevokeAllFor(userName);
        return Ok(UserDto.Of(user));
    }

    [HttpPut("{userName}/password")]
    public IActionResult SetPassword(string userName, [FromBody] SetPasswordRequest request)
    {
        if (!_users.SetPassword(userName, request.Password))
            return NotFoundError("Пользователь не найден");

        _sessions.RevokeAllFor(userName);
        return NoContent();
    }

    [HttpDelete("{userName}")]
    public IActionResult Delete(string userName)
    {
        if (userName.Equals(CurrentUser.UserName, StringComparison.OrdinalIgnoreCase))
            return BadInput("Нельзя удалить самого себя");

        if (!_users.Remove(userName))
            return BadInput("Пользователь не найден или это последний администратор");

        _sessions.RevokeAllFor(userName);
        _logger.LogInformation("Удалён пользователь {User}", userName);
        return NoContent();
    }

    private bool IsLastAdmin(string userName) =>
        _users.Find(userName) is { IsAdmin: true } && _users.All().Count(u => u.IsAdmin) == 1;
}
