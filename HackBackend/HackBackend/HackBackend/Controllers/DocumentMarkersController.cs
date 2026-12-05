using Application.CommandModels.Document;
using Application.DTO;
using Application.QueryModels.Document;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HackBackend.Controllers;

/// <summary>
/// Карточки документов, файлы PDF и проверки комплекта.
/// </summary>
[ApiController]
[Route("api/documents")]
[Authorize]
public class DocumentMarkersController(IMediator mediator, ILogger<DocumentMarkersController> logger) : ControllerBase
{
    private const int MaxPdfBytes = 20 * 1024 * 1024;

    /// <summary>
    /// Возвращает карточки текущего пользователя.
    /// </summary>
    [HttpGet]
    public Task<IActionResult> List(CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            if (CurrentUser.Id(User) is not int userId)
                return Unauthorized(new { error = "Войдите в систему." });

            return Ok(await mediator.Send(new GetDocumentMarkersQuery { UserId = userId }, cancellationToken));
        });

    /// <summary>
    /// Возвращает одну карточку документа.
    /// </summary>
    [HttpGet("{id:int}")]
    public Task<IActionResult> Get(int id, CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            if (CurrentUser.Id(User) is not int userId)
                return Unauthorized(new { error = "Войдите в систему." });

            return Ok(await mediator.Send(new GetDocumentMarkerQuery { Id = id, UserId = userId }, cancellationToken));
        });

    /// <summary>
    /// Возвращает PDF карточки.
    /// </summary>
    [HttpGet("{id:int}/file")]
    public Task<IActionResult> GetFile(int id, CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            if (CurrentUser.Id(User) is not int userId)
                return Unauthorized(new { error = "Войдите в систему." });

            var file = await mediator.Send(new GetDocumentFileQuery { DocumentId = id, UserId = userId }, cancellationToken);
            return File(file.Content, "application/pdf");
        });

    /// <summary>
    /// Возвращает проверку комплекта.
    /// </summary>
    [HttpGet("{id:int}/check")]
    public Task<IActionResult> GetCheck(int id, CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            if (CurrentUser.Id(User) is not int userId)
                return Unauthorized(new { error = "Войдите в систему." });

            return Ok(await mediator.Send(new GetDocumentCheckQuery { DocumentId = id, UserId = userId }, cancellationToken));
        });

    /// <summary>
    /// Добавляет одну карточку документа без файла.
    /// </summary>
    [HttpPost]
    public Task<IActionResult> Add([FromBody] CreateDocumentMarkerDto? request, CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            if (CurrentUser.Id(User) is not int userId)
                return Unauthorized(new { error = "Войдите в систему." });
            if (request is null)
                throw new ArgumentException("Пустое тело запроса.");

            var created = await mediator.Send(new AddDocumentMarkerCommand { UserId = userId, Document = request }, cancellationToken);
            return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
        });

    /// <summary>
    /// Принимает PDF, считает страницы и сохраняет карточку вместе с проверкой комплекта.
    /// </summary>
    [HttpPost("file")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(22 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 22 * 1024 * 1024)]
    public Task<IActionResult> AddFile(IFormFile? file, CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            if (CurrentUser.Id(User) is not int userId)
                return Unauthorized(new { error = "Войдите в систему." });
            if (file is null || file.Length == 0)
                throw new ArgumentException("Файл не передан.");
            if (file.Length > MaxPdfBytes)
                throw new ArgumentException("Файл больше 20 МБ.");

            await using var stream = file.OpenReadStream();
            using var buffer = new MemoryStream();
            await stream.CopyToAsync(buffer, cancellationToken);
            if (buffer.Length > MaxPdfBytes)
                throw new ArgumentException("Файл больше 20 МБ.");

            var created = await mediator.Send(new AddDocumentFileCommand
            {
                UserId = userId,
                FileName = file.FileName,
                Content = buffer.ToArray()
            }, cancellationToken);
            return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
        });

    /// <summary>
    /// Добавляет набор карточек документов одним сохранением.
    /// </summary>
    [HttpPost("batch")]
    public Task<IActionResult> AddRange([FromBody] List<CreateDocumentMarkerDto>? request, CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            if (CurrentUser.Id(User) is not int userId)
                return Unauthorized(new { error = "Войдите в систему." });
            if (request is null)
                throw new ArgumentException("Пустое тело запроса.");

            var created = await mediator.Send(new AddDocumentMarkersCommand { UserId = userId, Documents = request }, cancellationToken);
            return Ok(created);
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
            logger.LogError(exception, "Ошибка запроса карточек документов.");
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = "Не удалось выполнить запрос." });
        }
    }
}
