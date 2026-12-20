//Асарматова Томирис, ЕПИ-2-23.  Конвертер пакетов задач. Задание 3.

using System.Text.Json.Serialization;

namespace ProblemConverter.Api.Auth;

/// Роли приложения.
public static class Roles
{
    /// Может конвертировать пакеты в пределах выданных прав.
    public const string User = "User";

    /// Может всё: выдавать права, заводить пользователей, ставить модули.
    public const string Admin = "Admin";

    public static bool IsKnown(string? role) => role is User or Admin;
}

/// Право конвертировать из одного формата в другой.
/// Звёздочка означает «любой формат».
/// <param name="From">Формат источника или *.</param>
/// <param name="To">Формат получателя или *.</param>
public sealed record ConversionRight(string From, string To)
{
    public const string Any = "*";

    public bool Allows(string from, string to) =>
        Matches(From, from) && Matches(To, to);

    private static bool Matches(string pattern, string value) =>
        pattern == Any || pattern.Equals(value, StringComparison.OrdinalIgnoreCase);

    public override string ToString() => $"{From} → {To}";
}

/// Учётная запись.
public sealed class User
{
    public string UserName { get; set; } = "";

    /// Пароль хранится солёным хешем, а не как есть.
    public string PasswordHash { get; set; } = "";

    public string Role { get; set; } = Roles.User;

    /// Разрешённые направления конвертации. У администратора прав не спрашивают.
    public List<ConversionRight> Rights { get; set; } = new();

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.Now;

    /// Вычисляется из роли, поэтому в файл не пишется.
    [JsonIgnore]
    public bool IsAdmin => Role == Roles.Admin;

    /// Может ли пользователь выполнить это преобразование.
    public bool CanConvert(string from, string to) =>
        IsAdmin || Rights.Any(r => r.Allows(from, to));
}
