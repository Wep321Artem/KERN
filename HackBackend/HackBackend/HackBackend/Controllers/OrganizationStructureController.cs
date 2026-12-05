using Application.CommandModels.Organization;
using Application.DTO;
using Application.QueryModels.Organization;
using Domain.Enum;
using Domain.Exceptions;
using HackBackend.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HackBackend.Controllers;

/// <summary>
/// Конструктор организационных структур для администратора.
/// </summary>
[ApiController]
[Route("api/structure")]
[Authorize]
[RequirePermission(PermissionName.Admin)]
public class OrganizationStructureController(IMediator mediator, ILogger<OrganizationStructureController> logger) : ControllerBase
{
    /// <summary>
    /// Возвращает список структур.
    /// </summary>
    [HttpGet("organizations")]
    public Task<IActionResult> List(CancellationToken cancellationToken)
        => ExecuteAsync(async () => Ok(await mediator.Send(new ListOrganizationsQuery(), cancellationToken)));

    /// <summary>
    /// Возвращает дерево подразделений, должностей и действующих назначений.
    /// </summary>
    [HttpGet("organizations/{id:int}")]
    public Task<IActionResult> Get(int id, CancellationToken cancellationToken)
        => ExecuteAsync(async () => Ok(await mediator.Send(new GetOrganizationTreeQuery { Id = id }, cancellationToken)));

    /// <summary>
    /// Создаёт новую организационную структуру.
    /// </summary>
    [HttpPost("organizations")]
    public Task<IActionResult> Create([FromBody] CreateOrganizationDto? request, CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            if (request is null)
                throw new ArgumentException("Пустое тело запроса.");

            var created = await mediator.Send(new CreateOrganizationCommand { Organization = request }, cancellationToken);
            return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
        });

    /// <summary>
    /// Меняет название, описание и активность структуры.
    /// </summary>
    [HttpPut("organizations/{id:int}")]
    public Task<IActionResult> Update(int id, [FromBody] UpdateOrganizationDto? request, CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            if (request is null)
                throw new ArgumentException("Пустое тело запроса.");

            return Ok(await mediator.Send(new UpdateOrganizationCommand { Id = id, Organization = request }, cancellationToken));
        });

    /// <summary>
    /// Удаляет структуру без подразделений.
    /// </summary>
    [HttpDelete("organizations/{id:int}")]
    public Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            await mediator.Send(new DeleteOrganizationCommand { Id = id }, cancellationToken);
            return NoContent();
        });

    /// <summary>
    /// Добавляет подразделение. Без родителя оно становится корнем структуры.
    /// </summary>
    [HttpPost("organizations/{organizationId:int}/departments")]
    public Task<IActionResult> CreateDepartment(int organizationId, [FromBody] CreateDepartmentDto? request, CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            if (request is null)
                throw new ArgumentException("Пустое тело запроса.");

            return Ok(await mediator.Send(new CreateDepartmentCommand { OrganizationId = organizationId, Department = request }, cancellationToken));
        });

    /// <summary>
    /// Переименовывает подразделение или переносит его к другому родителю.
    /// </summary>
    [HttpPut("departments/{id:int}")]
    public Task<IActionResult> UpdateDepartment(int id, [FromBody] UpdateDepartmentDto? request, CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            if (request is null)
                throw new ArgumentException("Пустое тело запроса.");

            return Ok(await mediator.Send(new UpdateDepartmentCommand { Id = id, Department = request }, cancellationToken));
        });

    /// <summary>
    /// Удаляет подразделение без вложений и без должностей.
    /// </summary>
    [HttpDelete("departments/{id:int}")]
    public Task<IActionResult> DeleteDepartment(int id, CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            await mediator.Send(new DeleteDepartmentCommand { Id = id }, cancellationToken);
            return NoContent();
        });

    /// <summary>
    /// Добавляет должность в подразделение.
    /// </summary>
    [HttpPost("departments/{departmentId:int}/positions")]
    public Task<IActionResult> CreatePosition(int departmentId, [FromBody] CreatePositionDto? request, CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            if (request is null)
                throw new ArgumentException("Пустое тело запроса.");

            return Ok(await mediator.Send(new CreatePositionCommand { DepartmentId = departmentId, Position = request }, cancellationToken));
        });

    /// <summary>
    /// Меняет название, подразделение или вышестоящую должность.
    /// </summary>
    [HttpPut("positions/{id:int}")]
    public Task<IActionResult> UpdatePosition(int id, [FromBody] UpdatePositionDto? request, CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            if (request is null)
                throw new ArgumentException("Пустое тело запроса.");

            return Ok(await mediator.Send(new UpdatePositionCommand { Id = id, Position = request }, cancellationToken));
        });

    /// <summary>
    /// Удаляет должность без подчинённых и без действующих людей.
    /// </summary>
    [HttpDelete("positions/{id:int}")]
    public Task<IActionResult> DeletePosition(int id, CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            await mediator.Send(new DeletePositionCommand { Id = id }, cancellationToken);
            return NoContent();
        });

    /// <summary>
    /// Относит пользователя к должности, созданной в конструкторе.
    /// </summary>
    [HttpPost("positions/{positionId:int}/assignments")]
    public Task<IActionResult> Assign(int positionId, [FromBody] AssignPositionDto? request, CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            if (request is null)
                throw new ArgumentException("Пустое тело запроса.");

            return Ok(await mediator.Send(new AssignPositionCommand { PositionId = positionId, Assignment = request }, cancellationToken));
        });

    /// <summary>
    /// Снимает пользователя с должности. Запись остаётся в истории.
    /// </summary>
    [HttpPost("assignments/{id:int}/release")]
    public Task<IActionResult> Release(int id, CancellationToken cancellationToken)
        => ExecuteAsync(async () =>
        {
            await mediator.Send(new ReleaseAssignmentCommand { Id = id }, cancellationToken);
            return NoContent();
        });

    /// <summary>
    /// Переводит ошибки конструктора в ответы 400, 404 и 409.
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
            logger.LogError(exception, "Ошибка конструктора организационной структуры.");
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = "Не удалось выполнить запрос." });
        }
    }
}
