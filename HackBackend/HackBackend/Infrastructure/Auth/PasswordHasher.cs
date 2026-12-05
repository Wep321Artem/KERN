using Application.AuthAbstractions;

namespace Infrastructure.Auth;

/// <summary>
/// Хеширует пароли алгоритмом BCrypt.
/// </summary>
public class PasswordHasher : IPasswordHasher
{
    /// <summary>
    /// Возвращает BCrypt-хеш пароля.
    /// </summary>
    public string Generate(string password) =>
        BCrypt.Net.BCrypt.HashPassword(password);

    /// <summary>
    /// Сравнивает пароль с сохранённым BCrypt-хешем.
    /// </summary>
    public bool Verify(string password, string hashedPassword) =>
        BCrypt.Net.BCrypt.Verify(password, hashedPassword);
}
