using Domain.Enum;

namespace Application.AuthAbstractions;

/// <summary>
/// Права доступа пользователя.
/// </summary>
public interface IPermissionService
{
    /// <summary>
    /// Возвращает права активной учётной записи.
    /// </summary>
    Task<HashSet<PermissionName>> GetPermissionsAsync(int userId, CancellationToken cancellationToken = default);
}
