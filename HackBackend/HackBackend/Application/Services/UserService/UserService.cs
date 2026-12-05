using Application.AuthAbstractions;
using Application.RepositoryAbstruct;
using Application.ServicesAbstractions;
using Domain.Enum;
using Domain.Exceptions;
using Domain.ModelsEntity;

namespace Application.Services.UserService;

/// <summary>
/// Регистрация обычного пользователя и вход по email.
/// </summary>
public class UserService(IUserRepository userRepository, IPasswordHasher passwordHasher, IJwtProvider jwtProvider) : IUserService
{
    /// <summary>
    /// Создаёт активную учётную запись с ролью пользователя.
    /// </summary>
    public async Task Register(User user, string password, CancellationToken cancellationToken = default)
    {
        var name = user.Name?.Trim() ?? string.Empty;
        var email = user.Email?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Укажите имя.");

        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
            throw new ArgumentException("Укажите корректный email.");

        if (string.IsNullOrWhiteSpace(password) || password.Trim().Length < 6)
            throw new ArgumentException("Пароль должен содержать не меньше 6 символов.");

        if (name.Length > 200)
            throw new ArgumentException("Имя слишком длинное.");

        if (email.Length > 320)
            throw new ArgumentException("Email слишком длинный.");

        if (await userRepository.EmailExistsAsync(email, cancellationToken))
            throw new DuplicateEntityException($"Пользователь с email «{email}» уже зарегистрирован.");

        var roleId = await userRepository.GetRoleIdAsync(RoleName.User, cancellationToken)
            ?? throw new InvalidOperationException("Роль пользователя не найдена.");

        user.Name = name;
        user.Email = email;
        user.NormalizedEmail = email.ToUpperInvariant();
        user.PasswordHash = passwordHasher.Generate(password);
        user.RoleId = roleId;
        user.IsActive = true;
        user.CreatedAt = DateTime.UtcNow;
        await userRepository.AddAsync(user, cancellationToken);
    }

    /// <summary>
    /// Проверяет пароль активной учётной записи и выпускает JWT.
    /// </summary>
    public async Task<string> Login(string email, string password, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            throw new ArgumentException("Укажите email и пароль.");

        var user = await userRepository.GetByEmailAsync(email, cancellationToken);
        if (user is null || string.IsNullOrEmpty(user.PasswordHash) || !passwordHasher.Verify(password, user.PasswordHash))
            throw new InvalidCredentialsException();

        return jwtProvider.GenerateToken(user);
    }

    /// <summary>
    /// Возвращает активного пользователя вместе с ролью.
    /// </summary>
    public async Task<User> GetAsync(int userId, CancellationToken cancellationToken = default)
        => await userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw new KeyNotFoundException("Пользователь не найден.");
}
