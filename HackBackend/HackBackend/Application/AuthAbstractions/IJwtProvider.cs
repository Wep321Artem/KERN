using Domain.ModelsEntity;

namespace Application.AuthAbstractions;

/// <summary>
/// Выпуск JWT для аутентифицированного пользователя.
/// </summary>
public interface IJwtProvider
{
    /// <summary>
    /// Создаёт подписанный токен с идентификатором и ролью пользователя.
    /// </summary>
    string GenerateToken(User user);
}
