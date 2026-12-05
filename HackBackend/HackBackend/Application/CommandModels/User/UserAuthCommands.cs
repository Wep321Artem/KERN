using Application.DTO;
using MediatR;

namespace Application.CommandModels.User;

/// <summary>
/// Регистрация обычного пользователя.
/// </summary>
public class RegisterUserCommand : IRequest<Unit>
{
    /// <summary>
    /// Данные регистрации.
    /// </summary>
    public RegisterUserDTO User { get; set; } = new();
}

/// <summary>
/// Вход в систему. Результат — JWT.
/// </summary>
public class LoginUserCommand : IRequest<string>
{
    /// <summary>
    /// Данные входа.
    /// </summary>
    public LoginUserDTO User { get; set; } = new();
}
