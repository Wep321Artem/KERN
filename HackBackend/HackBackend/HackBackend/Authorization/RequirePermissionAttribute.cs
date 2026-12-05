using Domain.Enum;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace HackBackend.Authorization;

/// <summary>
/// Проверяет права на контроллере или методе.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
public class RequirePermissionAttribute : Attribute, IAsyncAuthorizationFilter
{
    private readonly PermissionName[] _permissions;

    /// <summary>
    /// Задаёт список прав, любого из которых достаточно.
    /// </summary>
    public RequirePermissionAttribute(params PermissionName[] permissions)
    {
        if (permissions.Length == 0)
            throw new ArgumentException("Нужно указать хотя бы одно право.", nameof(permissions));

        _permissions = permissions;
    }

    /// <summary>
    /// Возвращает 401 без аутентификации и 403 без нужного права.
    /// </summary>
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        if (context.HttpContext.User.Identity?.IsAuthenticated != true)
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        var authorization = context.HttpContext.RequestServices.GetRequiredService<IAuthorizationService>();
        var result = await authorization.AuthorizeAsync(
            context.HttpContext.User,
            null,
            new PermissionRequirement(_permissions));

        if (!result.Succeeded)
            context.Result = new ForbidResult();
    }
}
