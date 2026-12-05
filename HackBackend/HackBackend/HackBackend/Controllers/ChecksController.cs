using Application.QueryModels.Document;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HackBackend.Controllers;

/// <summary>
/// Список проверок комплекта текущего пользователя.
/// </summary>
[ApiController]
[Route("api/checks")]
[Authorize]
public class ChecksController(IMediator mediator, ILogger<ChecksController> logger) : ControllerBase
{
    /// <summary>
    /// Возвращает проверки текущего пользователя.
    /// </summary>
    [HttpGet]
    public Task<IActionResult> List(CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            if (CurrentUser.Id(User) is not int userId)
                return Unauthorized(new { error = "Войдите в систему." });

            return Ok(await mediator.Send(new GetDocumentChecksQuery { UserId = userId }, cancellationToken));
        });

    /// <summary>
    /// Переводит ошибки запроса в ответ 400.
    /// </summary>
    private async Task<IActionResult> ExecuteAsync(Func<Task<IActionResult>> action)
    {
        try
        {
            return await action();
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { error = exception.Message });
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Ошибка запроса проверок.");
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = "Не удалось выполнить запрос." });
        }
    }
}
