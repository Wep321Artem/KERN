using Application.Auth;
using Application.CommandModels.User;
using Application.DTO;
using Application.QueryModels.User;
using Domain.Enum;
using Domain.Exceptions;
using HackBackend.Authorization;
using Infrastructure.Auth;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace HackBackend.Controllers;

/// <summary>
/// Регистрация, вход и проверка текущего пользователя.
/// </summary>
[ApiController]
[Route("api")]
public class AuthController(
    IMediator mediator,
    IOptions<JwtOptions> jwtOptions,
    ILogger<AuthController> logger) : ControllerBase
{
    private const string TokenCookie = "Token";

    /// <summary>
    /// Регистрирует обычного пользователя.
    /// </summary>
    [AllowAnonymous]
    [HttpPost("register")]
    public Task<IActionResult> Register([FromBody] RegisterUserDTO? request, CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            if (request is null)
                throw new ArgumentException("Пустое тело запроса.");

            await mediator.Send(new RegisterUserCommand { User = request }, cancellationToken);

            return Ok();
        });

    /// <summary>
    /// Проверяет пароль, кладёт JWT в cookie Token и возвращает его в теле ответа.
    /// </summary>
    [AllowAnonymous]
    [HttpPost("login")]
    public Task<IActionResult> Login([FromBody] LoginUserDTO? request, CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            if (request is null)
                throw new ArgumentException("Пустое тело запроса.");

            var token = await mediator.Send(new LoginUserCommand { User = request }, cancellationToken);

            Response.Cookies.Append(TokenCookie, token, TokenCookieOptions());
            return Ok(token);
        });

    /// <summary>
    /// Удаляет cookie с токеном.
    /// </summary>
    [AllowAnonymous]
    [HttpPost("logout")]
    public IActionResult Logout()
    {
        Response.Cookies.Delete(TokenCookie, TokenCookieOptions());
        return NoContent();
    }

    /// <summary>
    /// Возвращает данные пользователя из токена. Нужно право Profile.
    /// </summary>
    [Authorize]
    [RequirePermission(PermissionName.Profile)]
    [HttpGet("me")]
    public Task<IActionResult> Me(CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            if (!int.TryParse(User.FindFirst(CustomClaims.UserId)?.Value, out var userId))
                return Unauthorized();

            var user = await mediator.Send(new GetCurrentUserQuery { UserId = userId }, cancellationToken);
            return Ok(user);
        });

    /// <summary>
    /// Проверяет доступ к разделу администратора.
    /// </summary>
    [Authorize]
    [RequirePermission(PermissionName.Admin)]
    [HttpGet("admin")]
    public Task<IActionResult> Admin(CancellationToken cancellationToken)
        => ExecuteAsync(async () => Ok(await mediator.Send(new GetAdminAccessQuery(), cancellationToken)));

    /// <summary>
    /// Переводит исключения авторизации в ответы 400, 401, 409 и 500.
    /// </summary>
    private async Task<IActionResult> ExecuteAsync(Func<Task<IActionResult>> action)
    {
        try
        {
            return await action();
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { error = exception.Message });
        }
        catch (InvalidCredentialsException exception)
        {
            return Unauthorized(new { error = exception.Message });
        }
        catch (DuplicateEntityException exception)
        {
            return Conflict(new { error = exception.Message });
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { error = exception.Message });
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Ошибка авторизации.");
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = "Не удалось выполнить запрос." });
        }
    }

    /// <summary>
    /// Параметры cookie Token: HttpOnly и срок жизни как у JWT.
    /// </summary>
    private CookieOptions TokenCookieOptions()
    {
        var hours = jwtOptions.Value.ExpiresHours > 0 ? jwtOptions.Value.ExpiresHours : 12;
        return new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Secure = Request.IsHttps,
            Path = "/",
            MaxAge = TimeSpan.FromHours(hours)
        };
    }
}
