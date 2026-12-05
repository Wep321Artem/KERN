using Application.RepositoryAbstruct;
using Domain.Enum;
using Domain.ModelsEntity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

/// <summary>
/// Доступ к пользователям, ролям и правам через EF Core.
/// </summary>
public class UserRepository(HackBackendDbContext db) : IUserRepository
{
    /// <summary>
    /// Ищет активного пользователя по нормализованному email и подгружает роль.
    /// </summary>
    public async Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email))
            return null;

        var normalized = email.Trim().ToUpperInvariant();
        return await db.Users
            .AsNoTracking()
            .Include(user => user.Role)
            .SingleOrDefaultAsync(user => user.NormalizedEmail == normalized && user.IsActive, cancellationToken);
    }

    /// <summary>
    /// Ищет активного пользователя по идентификатору и подгружает роль.
    /// </summary>
    public Task<User?> GetByIdAsync(int userId, CancellationToken cancellationToken = default)
        => db.Users
            .AsNoTracking()
            .Include(user => user.Role)
            .SingleOrDefaultAsync(user => user.Id == userId && user.IsActive, cancellationToken);

    /// <summary>
    /// Проверяет, есть ли учётная запись с таким email.
    /// </summary>
    public Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalized = email.Trim().ToUpperInvariant();
        return db.Users.AnyAsync(user => user.NormalizedEmail == normalized, cancellationToken);
    }

    /// <summary>
    /// Добавляет пользователя и сохраняет изменения.
    /// </summary>
    public async Task AddAsync(User user, CancellationToken cancellationToken = default)
    {
        db.Users.Add(user);
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Возвращает идентификатор роли по имени перечисления.
    /// </summary>
    public async Task<int?> GetRoleIdAsync(RoleName role, CancellationToken cancellationToken = default)
    {
        var name = role.ToString();
        return await db.Roles
            .Where(item => item.Name == name)
            .Select(item => (int?)item.Id)
            .SingleOrDefaultAsync(cancellationToken);
    }

    /// <summary>
    /// Собирает идентификаторы прав активной учётной записи.
    /// </summary>
    public async Task<HashSet<PermissionName>> GetPermissionsAsync(int userId, CancellationToken cancellationToken = default)
    {
        var ids = await db.Users
            .AsNoTracking()
            .Where(user => user.Id == userId && user.IsActive)
            .SelectMany(user => user.Role.Permissions.Select(permission => permission.Id))
            .ToListAsync(cancellationToken);

        return ids.Select(id => (PermissionName)id).ToHashSet();
    }

    /// <summary>
    /// Возвращает имена, в том числе неактивных учёток: действие уже совершено.
    /// </summary>
    public async Task<IReadOnlyDictionary<int, string>> GetNamesAsync(
        IReadOnlyCollection<int> userIds,
        CancellationToken cancellationToken = default)
    {
        if (userIds.Count == 0)
            return new Dictionary<int, string>();

        return await db.Users
            .AsNoTracking()
            .Where(user => userIds.Contains(user.Id))
            .ToDictionaryAsync(user => user.Id, user => user.Name, cancellationToken);
    }
}
