namespace Application.DTO;

/// <summary>
/// Данные для входа.
/// </summary>
public class LoginUserDTO
{
    /// <summary>
    /// Email.
    /// </summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Пароль.
    /// </summary>
    public string Password { get; set; } = string.Empty;
}
