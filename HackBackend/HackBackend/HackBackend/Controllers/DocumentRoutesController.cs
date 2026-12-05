using Application.CommandModels.Route;
using Application.DTO;
using Application.QueryModels.Route;
using Domain.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HackBackend.Controllers;

/// <summary>
/// Одна схема маршрута документов на учреждение. Доступна только администратору.
/// </summary>
[ApiController]
[Route("api/routes")]
[Authorize]
public class DocumentRoutesController(IMediator mediator, ILogger<DocumentRoutesController> logger) : ControllerBase
{
    /// <summary>
    /// Возвращает сохранённую схему.
    /// </summary>
    [HttpGet("current")]
    public Task<IActionResult> Get(CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            if (CurrentUser.Id(User) is not int userId)
                return Unauthorized(new { error = "Войдите в систему." });

            return Ok(await mediator.Send(new GetCurrentDocumentRouteQuery { UserId = userId }, cancellationToken));
        });

    /// <summary>
    /// Сохраняет схему маршрута.
    /// </summary>
    [HttpPut("current")]
    public Task<IActionResult> Save([FromBody] DocumentRouteDto? request, CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            if (CurrentUser.Id(User) is not int userId)
                return Unauthorized(new { error = "Войдите в систему." });
            if (request is null)
                throw new ArgumentException("Пустое тело запроса.");

            return Ok(await mediator.Send(new SaveDocumentRouteCommand { UserId = userId, Route = request }, cancellationToken));
        });

    /// <summary>
    /// Переводит ошибки запроса в ответы 400, 403 и 404.
    /// </summary>
    private async Task<IActionResult> ExecuteAsync(Func<Task<IActionResult>> action)
    {
        try
        {
            return await action();
        }
        catch (AccessDeniedException exception)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { error = exception.Message });
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { error = exception.Message });
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { error = exception.Message });
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Ошибка запроса схемы маршрута.");
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = "Не удалось выполнить запрос." });
        }
    }
}
