namespace Application.DTO;

/// <summary>
/// Краткие данные текущего пользователя из токена.
/// </summary>
public class CurrentUserDTO
{
    /// <summary>
    /// Идентификатор.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Имя.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Email.
    /// </summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Роль.
    /// </summary>
    public string Role { get; set; } = string.Empty;
}
