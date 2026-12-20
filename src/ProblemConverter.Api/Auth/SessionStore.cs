//Асарматова Томирис, ЕПИ-2-23.  Конвертер пакетов задач. Задание 3.

using System.Collections.Concurrent;
using System.Security.Cryptography;

namespace ProblemConverter.Api.Auth;

/// Выданные маркеры входа. Маркер живёт в памяти приложения:
/// после перезапуска нужно войти заново.
public sealed class SessionStore
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(12);

    private readonly ConcurrentDictionary<string, Session> _sessions = new();

    private sealed record Session(string UserName, DateTimeOffset ExpiresAt);

    /// Выдаёт новый маркер для пользователя.
    public string Issue(string userName)
    {
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .Replace('+', '-').Replace('/', '_').TrimEnd('=');

        _sessions[token] = new Session(userName, DateTimeOffset.Now.Add(Lifetime));
        Cleanup();
        return token;
    }

    /// Имя пользователя по маркеру или null, если маркер неизвестен или истёк.
    public string? Resolve(string token)
    {
        if (!_sessions.TryGetValue(token, out var session)) return null;

        if (session.ExpiresAt > DateTimeOffset.Now) return session.UserName;

        _sessions.TryRemove(token, out _);
        return null;
    }

    public void Revoke(string token) => _sessions.TryRemove(token, out _);

    /// Закрывает все сеансы пользователя: нужно при смене роли или прав.
    public void RevokeAllFor(string userName)
    {
        foreach (var (token, session) in _sessions)
            if (session.UserName.Equals(userName, StringComparison.OrdinalIgnoreCase))
                _sessions.TryRemove(token, out _);
    }

    private void Cleanup()
    {
        var now = DateTimeOffset.Now;

        foreach (var (token, session) in _sessions)
            if (session.ExpiresAt <= now)
                _sessions.TryRemove(token, out _);
    }
}
