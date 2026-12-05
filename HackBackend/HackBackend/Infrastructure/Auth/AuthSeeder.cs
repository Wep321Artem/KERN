using Domain.ModelsEntity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Infrastructure.Auth;

/// <summary>
/// Создаёт администратора, если такой email ещё не занят.
/// </summary>
public static class AuthSeeder
{
    /// <summary>
    /// Добавляет учётную запись администратора из секции Seed.
    /// </summary>
    public static async Task SeedAsync(
        HackBackendDbContext db,
        Application.AuthAbstractions.IPasswordHasher passwordHasher,
        IConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        var email = configuration["Seed:AdminEmail"]?.Trim();
        var password = configuration["Seed:AdminPassword"];
        var name = configuration["Seed:AdminName"]?.Trim();

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException("Seed:AdminEmail и Seed:AdminPassword должны быть заданы.");

        if (password.Length < 6)
            throw new InvalidOperationException("Seed:AdminPassword должен содержать не меньше 6 символов.");

        var normalized = email.ToUpperInvariant();
        if (await db.Users.AnyAsync(user => user.NormalizedEmail == normalized, cancellationToken))
            return;

        db.Users.Add(new User
        {
            Name = string.IsNullOrWhiteSpace(name) ? "Admin" : name,
            Email = email,
            NormalizedEmail = normalized,
            PasswordHash = passwordHasher.Generate(password),
            RoleId = (int)Domain.Enum.RoleName.Admin,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        });

        await db.SaveChangesAsync(cancellationToken);
    }
}
