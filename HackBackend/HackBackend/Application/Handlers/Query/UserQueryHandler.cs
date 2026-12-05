using Application.DTO;
using Application.Mapping;
using Application.QueryModels.User;
using Application.ServicesAbstractions;
using MediatR;

namespace Application.Handlers.Query;

/// <summary>
/// Читает текущего пользователя и ответ раздела администратора.
/// </summary>
public class UserQueryHandler(IUserService userService) :
    IRequestHandler<GetCurrentUserQuery, CurrentUserDTO>,
    IRequestHandler<GetAdminAccessQuery, AdminAccessDto>
{
    /// <summary>
    /// Возвращает карточку текущего пользователя.
    /// </summary>
    public async Task<CurrentUserDTO> Handle(GetCurrentUserQuery request, CancellationToken cancellationToken)
    {
        var user = await userService.GetAsync(request.UserId, cancellationToken);
        return UserMapper.ToDto(user);
    }

    /// <summary>
    /// Подтверждает доступ. Право уже проверено фильтром контроллера.
    /// </summary>
    public Task<AdminAccessDto> Handle(GetAdminAccessQuery request, CancellationToken cancellationToken)
        => Task.FromResult(new AdminAccessDto());
}
