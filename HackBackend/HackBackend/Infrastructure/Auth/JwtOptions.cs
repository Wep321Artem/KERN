namespace Infrastructure.Auth;

/// <summary>
/// Параметры подписи и срока жизни JWT.
/// </summary>
public class JwtOptions
{
    /// <summary>
    /// Имя секции в конфигурации.
    /// </summary>
    public const string SectionName = "JwtOptions";

    /// <summary>
    /// Секрет подписи. Не короче 32 символов.
    /// </summary>
    public string SecretKey { get; set; } = string.Empty;

    /// <summary>
    /// Издатель токена.
    /// </summary>
    public string Issuer { get; set; } = string.Empty;

    /// <summary>
    /// Получатель токена.
    /// </summary>
    public string Audience { get; set; } = string.Empty;

    /// <summary>
    /// Срок жизни токена в часах.
    /// </summary>
    public int ExpiresHours { get; set; } = 12;
}
