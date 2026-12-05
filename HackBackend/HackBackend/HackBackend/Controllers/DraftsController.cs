using System.Text.Json;
using Application.CommandModels.Draft;
using Application.DTO;
using Application.QueryModels.Draft;
using Application.Services.Drafts;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HackBackend.Controllers;

/// <summary>
/// Один черновик текущего пользователя.
/// </summary>
[ApiController]
[Route("api/drafts")]
[Authorize]
public class DraftsController(IMediator mediator, ILogger<DraftsController> logger) : ControllerBase
{
    /// <summary>
    /// Возвращает текущий черновик.
    /// </summary>
    [HttpGet("current")]
    public Task<IActionResult> Get(CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            if (CurrentUser.Id(User) is not int userId)
                return Unauthorized(new { error = "Войдите в систему." });

            return Ok(await mediator.Send(new GetCurrentDraftQuery { UserId = userId }, cancellationToken));
        });

    /// <summary>
    /// Создаёт или заменяет текущий черновик.
    /// </summary>
    [HttpPut("current")]
    public Task<IActionResult> Save([FromBody] SaveDraftDto? request, CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            if (CurrentUser.Id(User) is not int userId)
                return Unauthorized(new { error = "Войдите в систему." });
            if (request is null)
                throw new ArgumentException("Пустое тело запроса.");

            return Ok(await mediator.Send(new SaveDraftCommand { UserId = userId, Draft = request }, cancellationToken));
        });

    /// <summary>
    /// Оценивает присланный текст черновика. Сохранённый черновик не меняет.
    /// </summary>
    [HttpPost("current/review")]
    public async Task<IActionResult> Review()
    {
        if (CurrentUser.Id(User) is not int)
            return Unauthorized(new { error = "Войдите в систему." });

        DraftReviewRequestDto? request;
        try
        {
            request = await Request.ReadFromJsonAsync<DraftReviewRequestDto>();
        }
        catch (JsonException)
        {
            return BadRequest(new { error = "Тело запроса не является JSON." });
        }

        if (request is null)
            return BadRequest(new { error = "Тело запроса не является JSON." });

        var name = request.FileName?.Trim() ?? string.Empty;
        request.FileName = name.Length > 500 ? name[..500] : name;

        return Ok(DraftReview.Evaluate(request.Html));
    }

    /// <summary>
    /// Разворачивает суть в проект документа. Сохранённый черновик не меняет.
    /// </summary>
    [HttpPost("current/expand")]
    public async Task<IActionResult> Expand()
    {
        if (CurrentUser.Id(User) is not int)
            return Unauthorized(new { error = "Войдите в систему." });

        DraftExpandRequestDto? request;
        try
        {
            request = await Request.ReadFromJsonAsync<DraftExpandRequestDto>();
        }
        catch (JsonException)
        {
            return BadRequest(new { error = "Тело запроса не является JSON." });
        }

        if (request is null)
            return BadRequest(new { error = "Тело запроса не является JSON." });

        var gist = request.Gist?.Trim() ?? string.Empty;
        if (gist.Length == 0)
            return BadRequest(new { error = "Введите суть документа." });
        if (gist.Length > 4000)
            return BadRequest(new { error = "Суть документа не длиннее 4000 символов." });

        return Ok(DraftExpand.Expand(gist));
    }

    /// <summary>
    /// Удаляет текущий черновик.
    /// </summary>
    [HttpDelete("current")]
    public Task<IActionResult> Delete(CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            if (CurrentUser.Id(User) is not int userId)
                return Unauthorized(new { error = "Войдите в систему." });

            await mediator.Send(new DeleteDraftCommand { UserId = userId }, cancellationToken);
            return NoContent();
        });

    /// <summary>
    /// Переводит ошибки запроса в ответы 400 и 404.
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
        catch (ArgumentException exception)
        {
            return BadRequest(new { error = exception.Message });
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Ошибка запроса черновика.");
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = "Не удалось выполнить запрос." });
        }
    }
}
