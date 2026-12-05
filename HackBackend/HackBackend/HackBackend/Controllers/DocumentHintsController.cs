using System.Text.Json;
using Application.DTO;
using Infrastructure.Research;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HackBackend.Controllers;

/// <summary>
/// «Умный Т9»: подсказки на лету, пока пользователь пишет черновик.
/// </summary>
[ApiController]
[Route("api/documents")]
[Authorize]
public class DocumentHintsController(DocumentHintsClient hints) : ControllerBase
{
    private const int DefaultDebounceMs = 500;
    private const int MaxFragmentChars = 4000;

    /// <summary>
    /// Ищет по последним 500 символам похожий акт своего региона и похожее решение другого региона.
    /// </summary>
    [HttpPost("suggest-hints")]
    public async Task<IActionResult> Suggest(CancellationToken cancellationToken)
    {
        if (CurrentUser.Id(User) is not int)
            return Unauthorized(new { error = "Войдите в систему." });

        SuggestHintsRequestDto? request;
        try
        {
            request = await Request.ReadFromJsonAsync<SuggestHintsRequestDto>(cancellationToken);
        }
        catch (JsonException)
        {
            return BadRequest(new { error = "Тело запроса не является JSON." });
        }

        if (request is null)
            return BadRequest(new { error = "Тело запроса не является JSON." });

        var debounce = Math.Clamp(request.DebounceMs ?? DefaultDebounceMs, 200, 3000);
        var tail = hints.Tail(request.CurrentText);
        var result = await hints.SuggestAsync(tail, cancellationToken);
        result.DebounceMs = debounce;
        result.QueryChars = result.QueryChars == 0 ? tail.Length : result.QueryChars;
        return Ok(result);
    }

    /// <summary>
    /// Переписывает фрагмент другого региона под свой регион для вставки в черновик.
    /// </summary>
    [HttpPost("adapt-hint")]
    public async Task<IActionResult> Adapt(CancellationToken cancellationToken)
    {
        if (CurrentUser.Id(User) is not int)
            return Unauthorized(new { error = "Войдите в систему." });

        AdaptHintRequestDto? request;
        try
        {
            request = await Request.ReadFromJsonAsync<AdaptHintRequestDto>(cancellationToken);
        }
        catch (JsonException)
        {
            return BadRequest(new { error = "Тело запроса не является JSON." });
        }

        if (request is null)
            return BadRequest(new { error = "Тело запроса не является JSON." });

        var file = request.File?.Trim() ?? string.Empty;
        var text = request.Text?.Trim() ?? string.Empty;
        if (file.Length == 0)
            return BadRequest(new { error = "Укажите файл фрагмента." });
        if (text.Length == 0)
            return BadRequest(new { error = "Нет текста для адаптации." });
        if (text.Length > MaxFragmentChars)
            return BadRequest(new { error = "Фрагмент слишком длинный." });

        var (result, statusCode, error) = await hints.AdaptAsync(file, text, cancellationToken);
        return result is not null ? Ok(result) : StatusCode(statusCode, new { error });
    }
}
