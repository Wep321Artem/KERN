namespace Application.AuthAbstractions;

/// <summary>
/// Хеширование и проверка пароля.
/// </summary>
public interface IPasswordHasher
{
    /// <summary>
    /// Возвращает хеш пароля.
    /// </summary>
    string Generate(string password);

    /// <summary>
    /// Проверяет, что пароль соответствует сохранённому хешу.
    /// </summary>
    bool Verify(string password, string hashedPassword);
}
