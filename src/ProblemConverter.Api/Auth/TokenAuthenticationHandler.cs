//Асарматова Томирис, ЕПИ-2-23.  Конвертер пакетов задач. Задание 3.

using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace ProblemConverter.Api.Auth;

/// Проверка маркера из заголовка Authorization: Bearer.
/// Встраивается в обычный конвейер ASP.NET Core, поэтому работают
/// атрибуты [Authorize] и проверка ролей.
public sealed class TokenAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "ConverterToken";

    private readonly SessionStore _sessions;
    private readonly UserStore _users;

    public TokenAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        SessionStore sessions,
        UserStore users)
        : base(options, logger, encoder)
    {
        _sessions = sessions;
        _users = users;
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("Authorization", out var header))
            return Task.FromResult(AuthenticateResult.NoResult());

        var value = header.ToString();
        const string prefix = "Bearer ";

        if (!value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            return Task.FromResult(AuthenticateResult.NoResult());

        var token = value[prefix.Length..].Trim();
        if (token.Length == 0)
            return Task.FromResult(AuthenticateResult.NoResult());

        if (_sessions.Resolve(token) is not { } userName)
            return Task.FromResult(AuthenticateResult.Fail("Маркер недействителен или истёк"));

        if (_users.Find(userName) is not { } user)
            return Task.FromResult(AuthenticateResult.Fail("Пользователь больше не существует"));

        var identity = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.Name, user.UserName),
            new Claim(ClaimTypes.Role, user.Role)
        }, SchemeName);

        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
