using Application.AuthAbstractions;
using Application.RepositoryAbstruct;
using Domain.Enum;

namespace Application.Services.PermissionService;

/// <summary>
/// Загружает права пользователя из хранилища.
/// </summary>
public class PermissionService(IUserRepository userRepository) : IPermissionService
{
    /// <summary>
    /// Возвращает набор прав активной учётной записи.
    /// </summary>
    public Task<HashSet<PermissionName>> GetPermissionsAsync(int userId, CancellationToken cancellationToken = default)
        => userRepository.GetPermissionsAsync(userId, cancellationToken);
}
