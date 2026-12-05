using Microsoft.AspNetCore.Authorization;

namespace HackBackend.Middleware;

/// <summary>
/// Отсекает неаутентифицированные запросы к закрытым конечным точкам.
/// </summary>
public class AuthMiddleware(RequestDelegate next)
{
    /// <summary>
    /// Пропускает Swagger, анонимные и открытые конечные точки.
    /// Для конечной точки с авторизацией без пользователя возвращает 401.
    /// </summary>
    public async Task InvokeAsync(HttpContext context)
    {
        if (context.Request.Path.StartsWithSegments("/swagger"))
        {
            await next(context);
            return;
        }

        var endpoint = context.GetEndpoint();
        if (endpoint is null || IsAnonymous(endpoint) || !RequiresAuthorization(endpoint))
        {
            await next(context);
            return;
        }

        if (context.User.Identity?.IsAuthenticated != true)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.ContentType = "application/json; charset=utf-8";
            await context.Response.WriteAsJsonAsync(new { error = "Войдите в систему." });
            return;
        }

        await next(context);
    }

    /// <summary>
    /// Проверяет, есть ли у конечной точки требование авторизации.
    /// </summary>
    private static bool RequiresAuthorization(Endpoint endpoint) =>
        endpoint.Metadata.GetMetadata<IAuthorizeData>() is not null;

    /// <summary>
    /// Проверяет, разрешён ли доступ к конечной точке без аутентификации.
    /// </summary>
    private static bool IsAnonymous(Endpoint endpoint) =>
        endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null;
}
