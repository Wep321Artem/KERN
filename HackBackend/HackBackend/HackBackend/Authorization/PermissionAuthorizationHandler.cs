using Application.Auth;
using Application.AuthAbstractions;
using Microsoft.AspNetCore.Authorization;

namespace HackBackend.Authorization;

/// <summary>
/// Сверяет права из базы с требованием конечной точки.
/// </summary>
public class PermissionAuthorizationHandler(IServiceScopeFactory scopeFactory)
    : AuthorizationHandler<PermissionRequirement>
{
    /// <summary>
    /// Разрешает доступ, если у пользователя есть хотя бы одно требуемое право.
    /// </summary>
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        var userIdValue = context.User.FindFirst(CustomClaims.UserId)?.Value;
        if (!int.TryParse(userIdValue, out var userId))
            return;

        using var scope = scopeFactory.CreateScope();
        var permissions = await scope.ServiceProvider
            .GetRequiredService<IPermissionService>()
            .GetPermissionsAsync(userId);

        if (permissions.Intersect(requirement.Permissions).Any())
            context.Succeed(requirement);
    }
}
