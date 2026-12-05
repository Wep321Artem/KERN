using Domain.Enum;
using Microsoft.AspNetCore.Authorization;

namespace HackBackend.Authorization;

/// <summary>
/// Требование наличия хотя бы одного права.
/// </summary>
public class PermissionRequirement(PermissionName[] permissions) : IAuthorizationRequirement
{
    /// <summary>
    /// Права, любое из которых пропускает запрос.
    /// </summary>
    public PermissionName[] Permissions { get; } = permissions;
}
