using Domain.Enum;
using Domain.ModelsEntity;

namespace Application.RepositoryAbstruct;

/// <summary>
/// Хранение пользователей и их прав.
/// </summary>
public interface IUserRepository
{
    /// <summary>
    /// Ищет активного пользователя по email вместе с ролью.
    /// </summary>
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ищет активного пользователя по идентификатору вместе с ролью.
    /// </summary>
    Task<User?> GetByIdAsync(int userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Проверяет, занят ли email.
    /// </summary>
    Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default);

    /// <summary>
    /// Сохраняет нового пользователя.
    /// </summary>
    Task AddAsync(User user, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает идентификатор роли по её системному имени.
    /// </summary>
    Task<int?> GetRoleIdAsync(RoleName role, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает права пользователя.
    /// </summary>
    Task<HashSet<PermissionName>> GetPermissionsAsync(int userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает отображаемые имена по идентификаторам.
    /// </summary>
    Task<IReadOnlyDictionary<int, string>> GetNamesAsync(IReadOnlyCollection<int> userIds, CancellationToken cancellationToken = default);
}
