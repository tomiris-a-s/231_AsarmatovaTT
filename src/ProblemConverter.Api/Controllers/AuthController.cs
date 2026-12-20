//Асарматова Томирис, ЕПИ-2-23.  Конвертер пакетов задач. Задание 3.

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProblemConverter.Api.Auth;
using ProblemConverter.Api.Contracts;

namespace ProblemConverter.Api.Controllers;

/// Вход в приложение и сведения о текущем пользователе.
[Route("api/auth")]
public sealed class AuthController : ApiControllerBase
{
    private readonly UserStore _users;
    private readonly SessionStore _sessions;
    private readonly ILogger<AuthController> _logger;

    public AuthController(UserStore users, SessionStore sessions, ILogger<AuthController> logger)
        : base(users)
    {
        _users = users;
        _sessions = sessions;
        _logger = logger;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public ActionResult<LoginResponse> Login([FromBody] LoginRequest request)
    {
        var user = _users.Authenticate(request.UserName, request.Password);

        if (user is null)
        {
            _logger.LogInformation("Неудачный вход: {User}", request.UserName);
            return Problem(StatusCodes.Status401Unauthorized, "Неверное имя пользователя или пароль");
        }

        var token = _sessions.Issue(user.UserName);
        return Ok(new LoginResponse(token, UserDto.Of(user)));
    }

    [HttpPost("logout")]
    [Authorize]
    public IActionResult Logout()
    {
        var header = Request.Headers["Authorization"].ToString();

        if (header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            _sessions.Revoke(header["Bearer ".Length..].Trim());

        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    public ActionResult<UserDto> Me() => Ok(UserDto.Of(CurrentUser));
}
