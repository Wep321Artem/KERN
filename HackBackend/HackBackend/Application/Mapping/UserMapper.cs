using Application.DTO;
using Domain.ModelsEntity;

namespace Application.Mapping;

/// <summary>
/// Перевод пользователя между моделью и DTO.
/// </summary>
public static class UserMapper
{
    /// <summary>
    /// Собирает учётную запись из данных регистрации. Пароль остаётся у сервиса.
    /// </summary>
    public static User ToModel(RegisterUserDTO request) => new()
    {
        Name = request.Name?.Trim() ?? string.Empty,
        Email = request.Email?.Trim() ?? string.Empty
    };

    /// <summary>
    /// Краткие данные пользователя для ответа.
    /// </summary>
    public static CurrentUserDTO ToDto(User user) => new()
    {
        Id = user.Id,
        Name = user.Name,
        Email = user.Email,
        Role = user.Role?.Name ?? string.Empty
    };
}
