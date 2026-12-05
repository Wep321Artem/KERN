using Application.DTO;
using MediatR;

namespace Application.QueryModels.User;

/// <summary>
/// Возвращает текущего пользователя по идентификатору из токена.
/// </summary>
public class GetCurrentUserQuery : IRequest<CurrentUserDTO>
{
    /// <summary>
    /// Идентификатор пользователя.
    /// </summary>
    public int UserId { get; set; }
}

/// <summary>
/// Проверка входа в раздел администратора.
/// </summary>
public class GetAdminAccessQuery : IRequest<AdminAccessDto>;
