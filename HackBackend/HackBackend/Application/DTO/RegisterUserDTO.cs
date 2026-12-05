namespace Application.DTO;

/// <summary>
/// Данные для самостоятельной регистрации.
/// </summary>
public class RegisterUserDTO
{
    /// <summary>
    /// Имя.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Email.
    /// </summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Пароль.
    /// </summary>
    public string Password { get; set; } = string.Empty;
}
