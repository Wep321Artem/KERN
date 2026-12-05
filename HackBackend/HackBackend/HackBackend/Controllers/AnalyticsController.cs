using Application.CommandModels.Analytics;
using Application.DTO;
using Application.QueryModels.Analytics;
using Infrastructure.Research;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HackBackend.Controllers;

/// <summary>
/// Запись и чтение аналитической базы.
/// </summary>
[ApiController]
[Route("api/analytics")]
[Authorize]
public class AnalyticsController(
    IMediator mediator,
    AnalyticsExtractService extract,
    ILogger<AnalyticsController> logger) : ControllerBase
{
    /// <summary>
    /// Возвращает проекты.
    /// </summary>
    [HttpGet("projects")]
    public Task<IActionResult> ListProjects(CancellationToken cancellationToken)
        => ExecuteAsync(async () => Ok(await mediator.Send(new ListAnalyticsProjectsQuery(), cancellationToken)));

    /// <summary>
    /// Возвращает проект.
    /// </summary>
    [HttpGet("projects/{id:int}")]
    public Task<IActionResult> GetProject(int id, CancellationToken cancellationToken)
        => ExecuteAsync(async () => Ok(await mediator.Send(new GetAnalyticsProjectQuery { ProjectId = id }, cancellationToken)));

    /// <summary>
    /// Создаёт проект.
    /// </summary>
    [HttpPost("projects")]
    public Task<IActionResult> CreateProject([FromBody] AnalyticsProjectDto? request, CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            var created = await mediator.Send(new CreateAnalyticsProjectCommand { Project = Required(request) }, cancellationToken);
            return CreatedAtAction(nameof(GetProject), new { id = created.ProjectId }, created);
        });

    /// <summary>
    /// Обновляет проект.
    /// </summary>
    [HttpPut("projects/{id:int}")]
    public Task<IActionResult> UpdateProject(int id, [FromBody] AnalyticsProjectDto? request, CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            var project = Required(request);
            project.ProjectId = id;
            return Ok(await mediator.Send(new UpdateAnalyticsProjectCommand { Project = project }, cancellationToken));
        });

    /// <summary>
    /// Удаляет проект.
    /// </summary>
    [HttpDelete("projects/{id:int}")]
    public Task<IActionResult> DeleteProject(int id, CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            await mediator.Send(new DeleteAnalyticsProjectCommand { ProjectId = id }, cancellationToken);
            return NoContent();
        });

    /// <summary>
    /// Возвращает редакции.
    /// </summary>
    [HttpGet("versions")]
    public Task<IActionResult> ListVersions(CancellationToken cancellationToken)
        => ExecuteAsync(async () => Ok(await mediator.Send(new ListAnalyticsVersionsQuery(), cancellationToken)));

    /// <summary>
    /// Возвращает редакцию.
    /// </summary>
    [HttpGet("versions/{id:int}")]
    public Task<IActionResult> GetVersion(int id, CancellationToken cancellationToken)
        => ExecuteAsync(async () => Ok(await mediator.Send(new GetAnalyticsVersionQuery { VersionId = id }, cancellationToken)));

    /// <summary>
    /// Создаёт редакцию.
    /// </summary>
    [HttpPost("versions")]
    public Task<IActionResult> CreateVersion([FromBody] AnalyticsVersionDto? request, CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            var created = await mediator.Send(new CreateAnalyticsVersionCommand { Version = Required(request) }, cancellationToken);
            return CreatedAtAction(nameof(GetVersion), new { id = created.VersionId }, created);
        });

    /// <summary>
    /// Обновляет редакцию.
    /// </summary>
    [HttpPut("versions/{id:int}")]
    public Task<IActionResult> UpdateVersion(int id, [FromBody] AnalyticsVersionDto? request, CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            var version = Required(request);
            version.VersionId = id;
            return Ok(await mediator.Send(new UpdateAnalyticsVersionCommand { Version = version }, cancellationToken));
        });

    /// <summary>
    /// Удаляет редакцию.
    /// </summary>
    [HttpDelete("versions/{id:int}")]
    public Task<IActionResult> DeleteVersion(int id, CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            await mediator.Send(new DeleteAnalyticsVersionCommand { VersionId = id }, cancellationToken);
            return NoContent();
        });

    /// <summary>
    /// Возвращает прогоны проверки.
    /// </summary>
    [HttpGet("checks")]
    public Task<IActionResult> ListChecks(CancellationToken cancellationToken)
        => ExecuteAsync(async () => Ok(await mediator.Send(new ListAnalyticsChecksQuery(), cancellationToken)));

    /// <summary>
    /// Возвращает прогон проверки.
    /// </summary>
    [HttpGet("checks/{id:int}")]
    public Task<IActionResult> GetCheck(int id, CancellationToken cancellationToken)
        => ExecuteAsync(async () => Ok(await mediator.Send(new GetAnalyticsCheckQuery { CheckId = id }, cancellationToken)));

    /// <summary>
    /// Создаёт прогон проверки.
    /// </summary>
    [HttpPost("checks")]
    public Task<IActionResult> CreateCheck([FromBody] AnalyticsCheckDto? request, CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            var created = await mediator.Send(new CreateAnalyticsCheckCommand { Check = Required(request) }, cancellationToken);
            return CreatedAtAction(nameof(GetCheck), new { id = created.CheckId }, created);
        });

    /// <summary>
    /// Обновляет прогон проверки.
    /// </summary>
    [HttpPut("checks/{id:int}")]
    public Task<IActionResult> UpdateCheck(int id, [FromBody] AnalyticsCheckDto? request, CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            var check = Required(request);
            check.CheckId = id;
            return Ok(await mediator.Send(new UpdateAnalyticsCheckCommand { Check = check }, cancellationToken));
        });

    /// <summary>
    /// Удаляет прогон проверки.
    /// </summary>
    [HttpDelete("checks/{id:int}")]
    public Task<IActionResult> DeleteCheck(int id, CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            await mediator.Send(new DeleteAnalyticsCheckCommand { CheckId = id }, cancellationToken);
            return NoContent();
        });

    /// <summary>
    /// Возвращает замечания.
    /// </summary>
    [HttpGet("findings")]
    public Task<IActionResult> ListFindings(CancellationToken cancellationToken)
        => ExecuteAsync(async () => Ok(await mediator.Send(new ListAnalyticsFindingsQuery(), cancellationToken)));

    /// <summary>
    /// Возвращает замечание.
    /// </summary>
    [HttpGet("findings/{id:int}")]
    public Task<IActionResult> GetFinding(int id, CancellationToken cancellationToken)
        => ExecuteAsync(async () => Ok(await mediator.Send(new GetAnalyticsFindingQuery { FindingId = id }, cancellationToken)));

    /// <summary>
    /// Создаёт замечание.
    /// </summary>
    [HttpPost("findings")]
    public Task<IActionResult> CreateFinding([FromBody] AnalyticsFindingDto? request, CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            var created = await mediator.Send(new CreateAnalyticsFindingCommand { Finding = Required(request) }, cancellationToken);
            return CreatedAtAction(nameof(GetFinding), new { id = created.FindingId }, created);
        });

    /// <summary>
    /// Обновляет замечание.
    /// </summary>
    [HttpPut("findings/{id:int}")]
    public Task<IActionResult> UpdateFinding(int id, [FromBody] AnalyticsFindingDto? request, CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            var finding = Required(request);
            finding.FindingId = id;
            return Ok(await mediator.Send(new UpdateAnalyticsFindingCommand { Finding = finding }, cancellationToken));
        });

    /// <summary>
    /// Удаляет замечание.
    /// </summary>
    [HttpDelete("findings/{id:int}")]
    public Task<IActionResult> DeleteFinding(int id, CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            await mediator.Send(new DeleteAnalyticsFindingCommand { FindingId = id }, cancellationToken);
            return NoContent();
        });

    /// <summary>
    /// Возвращает паспорта проверок.
    /// </summary>
    [HttpGet("extractions")]
    public Task<IActionResult> ListExtractions(CancellationToken cancellationToken)
        => ExecuteAsync(async () => Ok(await mediator.Send(new ListAnalyticsExtractionsQuery(), cancellationToken)));

    /// <summary>
    /// Возвращает паспорт прогона.
    /// </summary>
    [HttpGet("extractions/{checkId:int}")]
    public Task<IActionResult> GetExtraction(int checkId, CancellationToken cancellationToken)
        => ExecuteAsync(async () => Ok(await mediator.Send(new GetAnalyticsExtractionQuery { CheckId = checkId }, cancellationToken)));

    /// <summary>
    /// Создаёт паспорт прогона.
    /// </summary>
    [HttpPost("extractions")]
    public Task<IActionResult> CreateExtraction([FromBody] AnalyticsExtractionDto? request, CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            var created = await mediator.Send(new CreateAnalyticsExtractionCommand { Extraction = Required(request) }, cancellationToken);
            return CreatedAtAction(nameof(GetExtraction), new { checkId = created.CheckId }, created);
        });

    /// <summary>
    /// Обновляет паспорт прогона.
    /// </summary>
    [HttpPut("extractions/{checkId:int}")]
    public Task<IActionResult> UpdateExtraction(int checkId, [FromBody] AnalyticsExtractionDto? request, CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            var extraction = Required(request);
            extraction.CheckId = checkId;
            return Ok(await mediator.Send(new UpdateAnalyticsExtractionCommand { Extraction = extraction }, cancellationToken));
        });

    /// <summary>
    /// Удаляет паспорт прогона.
    /// </summary>
    [HttpDelete("extractions/{checkId:int}")]
    public Task<IActionResult> DeleteExtraction(int checkId, CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            await mediator.Send(new DeleteAnalyticsExtractionCommand { CheckId = checkId }, cancellationToken);
            return NoContent();
        });

    /// <summary>
    /// Возвращает решения.
    /// </summary>
    [HttpGet("decisions")]
    public Task<IActionResult> ListDecisions(CancellationToken cancellationToken)
        => ExecuteAsync(async () => Ok(await mediator.Send(new ListAnalyticsDecisionsQuery(), cancellationToken)));

    /// <summary>
    /// Возвращает решение.
    /// </summary>
    [HttpGet("decisions/{id:int}")]
    public Task<IActionResult> GetDecision(int id, CancellationToken cancellationToken)
        => ExecuteAsync(async () => Ok(await mediator.Send(new GetAnalyticsDecisionQuery { DecisionId = id }, cancellationToken)));

    /// <summary>
    /// Создаёт решение.
    /// </summary>
    [HttpPost("decisions")]
    public Task<IActionResult> CreateDecision([FromBody] AnalyticsDecisionDto? request, CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            var created = await mediator.Send(new CreateAnalyticsDecisionCommand { Decision = Required(request) }, cancellationToken);
            return CreatedAtAction(nameof(GetDecision), new { id = created.DecisionId }, created);
        });

    /// <summary>
    /// Обновляет решение.
    /// </summary>
    [HttpPut("decisions/{id:int}")]
    public Task<IActionResult> UpdateDecision(int id, [FromBody] AnalyticsDecisionDto? request, CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            var decision = Required(request);
            decision.DecisionId = id;
            return Ok(await mediator.Send(new UpdateAnalyticsDecisionCommand { Decision = decision }, cancellationToken));
        });

    /// <summary>
    /// Сколько актов вышло. Год необязателен.
    /// </summary>
    [HttpGet("reports/acts")]
    public Task<IActionResult> Acts([FromQuery] int? year, CancellationToken cancellationToken)
        => ExecuteAsync(async () => Ok(await mediator.Send(new GetActReportQuery { Year = year }, cancellationToken)), "Не удалось загрузить отчёт");

    /// <summary>
    /// Какие решения приняты.
    /// </summary>
    [HttpGet("reports/decisions")]
    public Task<IActionResult> Decisions([FromQuery] int? year, CancellationToken cancellationToken)
        => ExecuteAsync(async () => Ok(await mediator.Send(new GetDecisionReportQuery { Year = year }, cancellationToken)), "Не удалось загрузить отчёт");

    /// <summary>
    /// Какие суммы названы.
    /// </summary>
    [HttpGet("reports/amounts")]
    public Task<IActionResult> Amounts([FromQuery] int? year, CancellationToken cancellationToken)
        => ExecuteAsync(async () => Ok(await mediator.Send(new GetAmountReportQuery { Year = year }, cancellationToken)), "Не удалось загрузить отчёт");

    /// <summary>
    /// Что сделали пользователи с документами.
    /// </summary>
    [HttpGet("reports/activity")]
    public Task<IActionResult> Activity([FromQuery] int? year, CancellationToken cancellationToken)
        => ExecuteAsync(async () => Ok(await mediator.Send(new GetActivityReportQuery { Year = year }, cancellationToken)), "Не удалось загрузить отчёт");

    /// <summary>
    /// Сразу запускает разбор архива, не дожидаясь полуночи.
    /// </summary>
    [HttpPost("extract")]
    public async Task<IActionResult> Extract(CancellationToken cancellationToken)
    {
        var run = await extract.RunNowAsync(cancellationToken);
        if (run.StatusCode == 400)
            return BadRequest(new { error = run.Body });
        if (run.StatusCode == 409)
            return Conflict(new { error = run.Body });
        if (run.StatusCode is >= 200 and < 300)
            return Content(run.Body, "application/json");

        return StatusCode(StatusCodes.Status502BadGateway, new { error = "КантДок не выполнил разбор.", detail = run.Body });
    }

    /// <summary>
    /// Записывает дату, решения и суммы пакета актов.
    /// </summary>
    [HttpPost("metrics")]
    public Task<IActionResult> SaveMetrics([FromBody] AnalyticsMetricsBatchDto? request, CancellationToken cancellationToken)
        => ExecuteAsync(async () => Ok(await mediator.Send(
            new SaveAnalyticsMetricsCommand { Items = request?.Items ?? [] },
            cancellationToken)));

    /// <summary>
    /// Записывает акт, разобранный по индексу архива.
    /// </summary>
    [HttpPost("ingest")]
    public Task<IActionResult> Ingest([FromBody] AnalyticsIngestDto? request, CancellationToken cancellationToken)
        => ExecuteAsync(async () => Ok(await mediator.Send(new IngestAnalyticsCommand { Report = Required(request) }, cancellationToken)));

    /// <summary>
    /// Удаляет решение.
    /// </summary>
    [HttpDelete("decisions/{id:int}")]
    public Task<IActionResult> DeleteDecision(int id, CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            await mediator.Send(new DeleteAnalyticsDecisionCommand { DecisionId = id }, cancellationToken);
            return NoContent();
        });

    private static T Required<T>(T? request) where T : class
        => request ?? throw new ArgumentException("Пустое тело запроса.");

    /// <summary>
    /// Переводит ошибки запроса в ответы 400 и 404.
    /// </summary>
    private async Task<IActionResult> ExecuteAsync(Func<Task<IActionResult>> action, string failure = "Не удалось выполнить запрос.")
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
            logger.LogError(exception, "Ошибка запроса аналитики.");
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = failure });
        }
    }
}
