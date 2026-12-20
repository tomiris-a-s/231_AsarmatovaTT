//Асарматова Томирис, ЕПИ-2-23.  Конвертер пакетов задач. Задание 3.

using System.ComponentModel.DataAnnotations;

namespace ProblemConverter.Api.Contracts;

/// Вход в приложение.
public sealed class LoginRequest
{
    [Required(ErrorMessage = "Укажите имя пользователя")]
    public string UserName { get; set; } = "";

    [Required(ErrorMessage = "Укажите пароль")]
    public string Password { get; set; } = "";
}

/// Запрос на преобразование загруженного пакета.
public sealed class ConvertRequest
{
    [Required(ErrorMessage = "Укажите формат получателя")]
    public string TargetFormat { get; set; } = "";
}

/// Новая учётная запись.
public sealed class CreateUserRequest
{
    [Required(ErrorMessage = "Укажите имя пользователя")]
    [RegularExpression("^[A-Za-z0-9_.-]{3,32}$",
        ErrorMessage = "Имя: от 3 до 32 символов, латиница, цифры и знаки _ . -")]
    public string UserName { get; set; } = "";

    [Required(ErrorMessage = "Укажите пароль")]
    [MinLength(3, ErrorMessage = "Пароль не короче 3 символов")]
    public string Password { get; set; } = "";

    public string Role { get; set; } = Auth.Roles.User;

    public List<RightDto> Rights { get; set; } = new();
}

/// Новый набор прав пользователя.
public sealed class SetRightsRequest
{
    public List<RightDto> Rights { get; set; } = new();
}

/// Смена роли.
public sealed class SetRoleRequest
{
    [Required]
    public string Role { get; set; } = "";
}

/// Смена пароля.
public sealed class SetPasswordRequest
{
    [Required(ErrorMessage = "Укажите пароль")]
    [MinLength(3, ErrorMessage = "Пароль не короче 3 символов")]
    public string Password { get; set; } = "";
}
