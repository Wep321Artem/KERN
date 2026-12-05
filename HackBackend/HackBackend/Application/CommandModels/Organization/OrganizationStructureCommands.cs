using Application.DTO;
using MediatR;

namespace Application.CommandModels.Organization;

/// <summary>
/// Создаёт организационную структуру.
/// </summary>
public class CreateOrganizationCommand : IRequest<OrganizationDto>
{
    /// <summary>
    /// Данные структуры.
    /// </summary>
    public CreateOrganizationDto Organization { get; set; } = new();
}

/// <summary>
/// Изменяет организационную структуру.
/// </summary>
public class UpdateOrganizationCommand : IRequest<OrganizationDto>
{
    /// <summary>
    /// Идентификатор структуры.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Новые данные.
    /// </summary>
    public UpdateOrganizationDto Organization { get; set; } = new();
}

/// <summary>
/// Удаляет пустую организационную структуру.
/// </summary>
public class DeleteOrganizationCommand : IRequest<Unit>
{
    /// <summary>
    /// Идентификатор структуры.
    /// </summary>
    public int Id { get; set; }
}

/// <summary>
/// Добавляет подразделение.
/// </summary>
public class CreateDepartmentCommand : IRequest<DepartmentNodeDto>
{
    /// <summary>
    /// Структура.
    /// </summary>
    public int OrganizationId { get; set; }

    /// <summary>
    /// Данные подразделения.
    /// </summary>
    public CreateDepartmentDto Department { get; set; } = new();
}

/// <summary>
/// Изменяет подразделение.
/// </summary>
public class UpdateDepartmentCommand : IRequest<DepartmentNodeDto>
{
    /// <summary>
    /// Идентификатор подразделения.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Новые данные.
    /// </summary>
    public UpdateDepartmentDto Department { get; set; } = new();
}

/// <summary>
/// Удаляет подразделение.
/// </summary>
public class DeleteDepartmentCommand : IRequest<Unit>
{
    /// <summary>
    /// Идентификатор подразделения.
    /// </summary>
    public int Id { get; set; }
}

/// <summary>
/// Добавляет должность.
/// </summary>
public class CreatePositionCommand : IRequest<PositionDto>
{
    /// <summary>
    /// Подразделение.
    /// </summary>
    public int DepartmentId { get; set; }

    /// <summary>
    /// Данные должности.
    /// </summary>
    public CreatePositionDto Position { get; set; } = new();
}

/// <summary>
/// Изменяет должность.
/// </summary>
public class UpdatePositionCommand : IRequest<PositionDto>
{
    /// <summary>
    /// Идентификатор должности.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Новые данные.
    /// </summary>
    public UpdatePositionDto Position { get; set; } = new();
}

/// <summary>
/// Удаляет должность.
/// </summary>
public class DeletePositionCommand : IRequest<Unit>
{
    /// <summary>
    /// Идентификатор должности.
    /// </summary>
    public int Id { get; set; }
}

/// <summary>
/// Назначает пользователя на должность.
/// </summary>
public class AssignPositionCommand : IRequest<PositionAssignmentDto>
{
    /// <summary>
    /// Должность.
    /// </summary>
    public int PositionId { get; set; }

    /// <summary>
    /// Данные назначения.
    /// </summary>
    public AssignPositionDto Assignment { get; set; } = new();
}

/// <summary>
/// Снимает пользователя с должности.
/// </summary>
public class ReleaseAssignmentCommand : IRequest<Unit>
{
    /// <summary>
    /// Идентификатор назначения.
    /// </summary>
    public int Id { get; set; }
}
