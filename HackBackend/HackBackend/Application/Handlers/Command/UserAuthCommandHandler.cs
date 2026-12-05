using Application.CommandModels.User;
using Application.Mapping;
using Application.ServicesAbstractions;
using MediatR;

namespace Application.Handlers.Command;

/// <summary>
/// Обрабатывает регистрацию и вход.
/// </summary>
public class UserAuthCommandHandler(IUserService userService) :
    IRequestHandler<RegisterUserCommand, Unit>,
    IRequestHandler<LoginUserCommand, string>
{
    /// <summary>
    /// Переводит данные регистрации в модель и создаёт пользователя.
    /// </summary>
    public async Task<Unit> Handle(RegisterUserCommand request, CancellationToken cancellationToken)
    {
        var user = UserMapper.ToModel(request.User);
        await userService.Register(user, request.User.Password, cancellationToken);
        return Unit.Value;
    }

    /// <summary>
    /// Выполняет вход и возвращает JWT.
    /// </summary>
    public Task<string> Handle(LoginUserCommand request, CancellationToken cancellationToken)
        => userService.Login(request.User.Email, request.User.Password, cancellationToken);
}
