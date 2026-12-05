using System.Security.Claims;
using Application.Auth;

namespace HackBackend;

/// <summary>
/// Идентификатор пользователя из JWT.
/// </summary>
internal static class CurrentUser
{
    /// <summary>
    /// Возвращает идентификатор или пустое значение, если утверждения нет.
    /// </summary>
    public static int? Id(ClaimsPrincipal user)
        => int.TryParse(user.FindFirst(CustomClaims.UserId)?.Value, out var id) && id > 0 ? id : null;
}
