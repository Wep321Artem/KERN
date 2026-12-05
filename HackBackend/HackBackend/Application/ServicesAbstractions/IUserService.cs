using Domain.ModelsEntity;

namespace Application.ServicesAbstractions;

/// <summary>
/// Регистрация, вход и чтение пользователей.
/// </summary>
public interface IUserService
{
    /// <summary>
    /// Создаёт обычного пользователя.
    /// </summary>
    Task Register(User user, string password, CancellationToken cancellationToken = default);

    /// <summary>
    /// Проверяет пароль и возвращает JWT.
    /// </summary>
    Task<string> Login(string email, string password, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает активного пользователя вместе с ролью.
    /// </summary>
    Task<User> GetAsync(int userId, CancellationToken cancellationToken = default);
}
