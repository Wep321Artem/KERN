using Application.CommandModels.Organization;
using Application.DTO;
using Application.Mapping;
using Application.ServicesAbstractions;
using MediatR;

namespace Application.Handlers.Command;

/// <summary>
/// Команды конструктора: переводит DTO в модели, вызывает сервис и собирает ответ.
/// </summary>
public class OrganizationStructureCommandHandler(IOrganizationStructureService structure) :
    IRequestHandler<CreateOrganizationCommand, OrganizationDto>,
    IRequestHandler<UpdateOrganizationCommand, OrganizationDto>,
    IRequestHandler<DeleteOrganizationCommand, Unit>,
    IRequestHandler<CreateDepartmentCommand, DepartmentNodeDto>,
    IRequestHandler<UpdateDepartmentCommand, DepartmentNodeDto>,
    IRequestHandler<DeleteDepartmentCommand, Unit>,
    IRequestHandler<CreatePositionCommand, PositionDto>,
    IRequestHandler<UpdatePositionCommand, PositionDto>,
    IRequestHandler<DeletePositionCommand, Unit>,
    IRequestHandler<AssignPositionCommand, PositionAssignmentDto>,
    IRequestHandler<ReleaseAssignmentCommand, Unit>
{
    /// <summary>
    /// Создаёт структуру.
    /// </summary>
    public async Task<OrganizationDto> Handle(CreateOrganizationCommand request, CancellationToken cancellationToken)
    {
        var saved = await structure.CreateOrganizationAsync(OrganizationStructureMapper.ToModel(request.Organization), cancellationToken);
        return OrganizationStructureMapper.ToDto(saved);
    }

    /// <summary>
    /// Изменяет структуру.
    /// </summary>
    public async Task<OrganizationDto> Handle(UpdateOrganizationCommand request, CancellationToken cancellationToken)
    {
        var saved = await structure.UpdateOrganizationAsync(request.Id, OrganizationStructureMapper.ToModel(request.Organization), cancellationToken);
        return OrganizationStructureMapper.ToDto(saved);
    }

    /// <summary>
    /// Удаляет пустую структуру.
    /// </summary>
    public async Task<Unit> Handle(DeleteOrganizationCommand request, CancellationToken cancellationToken)
    {
        await structure.DeleteOrganizationAsync(request.Id, cancellationToken);
        return Unit.Value;
    }

    /// <summary>
    /// Добавляет подразделение.
    /// </summary>
    public async Task<DepartmentNodeDto> Handle(CreateDepartmentCommand request, CancellationToken cancellationToken)
    {
        var saved = await structure.CreateDepartmentAsync(
            OrganizationStructureMapper.ToModel(request.OrganizationId, request.Department),
            cancellationToken);
        return OrganizationStructureMapper.ToDto(saved);
    }

    /// <summary>
    /// Изменяет подразделение.
    /// </summary>
    public async Task<DepartmentNodeDto> Handle(UpdateDepartmentCommand request, CancellationToken cancellationToken)
    {
        var saved = await structure.UpdateDepartmentAsync(request.Id, OrganizationStructureMapper.ToModel(request.Department), cancellationToken);
        return OrganizationStructureMapper.ToDto(saved);
    }

    /// <summary>
    /// Удаляет подразделение.
    /// </summary>
    public async Task<Unit> Handle(DeleteDepartmentCommand request, CancellationToken cancellationToken)
    {
        await structure.DeleteDepartmentAsync(request.Id, cancellationToken);
        return Unit.Value;
    }

    /// <summary>
    /// Добавляет должность.
    /// </summary>
    public async Task<PositionDto> Handle(CreatePositionCommand request, CancellationToken cancellationToken)
    {
        var saved = await structure.CreatePositionAsync(
            OrganizationStructureMapper.ToModel(request.DepartmentId, request.Position),
            cancellationToken);
        return OrganizationStructureMapper.ToDto(saved);
    }

    /// <summary>
    /// Изменяет должность.
    /// </summary>
    public async Task<PositionDto> Handle(UpdatePositionCommand request, CancellationToken cancellationToken)
    {
        var saved = await structure.UpdatePositionAsync(request.Id, OrganizationStructureMapper.ToModel(request.Position), cancellationToken);
        return OrganizationStructureMapper.ToDto(saved);
    }

    /// <summary>
    /// Удаляет должность.
    /// </summary>
    public async Task<Unit> Handle(DeletePositionCommand request, CancellationToken cancellationToken)
    {
        await structure.DeletePositionAsync(request.Id, cancellationToken);
        return Unit.Value;
    }

    /// <summary>
    /// Назначает пользователя на должность.
    /// </summary>
    public async Task<PositionAssignmentDto> Handle(AssignPositionCommand request, CancellationToken cancellationToken)
    {
        var saved = await structure.AssignAsync(
            OrganizationStructureMapper.ToModel(request.PositionId, request.Assignment),
            cancellationToken);
        return OrganizationStructureMapper.ToDto(saved);
    }

    /// <summary>
    /// Снимает пользователя с должности.
    /// </summary>
    public async Task<Unit> Handle(ReleaseAssignmentCommand request, CancellationToken cancellationToken)
    {
        await structure.ReleaseAsync(request.Id, cancellationToken);
        return Unit.Value;
    }
}
