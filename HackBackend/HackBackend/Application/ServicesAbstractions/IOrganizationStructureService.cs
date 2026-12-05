using Domain.ModelsEntity;

namespace Application.ServicesAbstractions;

/// <summary>
/// Конструктор организационных структур. Работает с моделями, без DTO.
/// </summary>
public interface IOrganizationStructureService
{
    /// <summary>
    /// Возвращает список структур.
    /// </summary>
    Task<List<Organization>> ListAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает структуру с подразделениями, должностями и действующими назначениями.
    /// </summary>
    Task<Organization> GetAsync(int organizationId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Создаёт структуру.
    /// </summary>
    Task<Organization> CreateOrganizationAsync(Organization organization, CancellationToken cancellationToken = default);

    /// <summary>
    /// Изменяет структуру.
    /// </summary>
    Task<Organization> UpdateOrganizationAsync(int organizationId, Organization changes, CancellationToken cancellationToken = default);

    /// <summary>
    /// Удаляет пустую структуру.
    /// </summary>
    Task DeleteOrganizationAsync(int organizationId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Добавляет подразделение.
    /// </summary>
    Task<Department> CreateDepartmentAsync(Department department, CancellationToken cancellationToken = default);

    /// <summary>
    /// Изменяет подразделение.
    /// </summary>
    Task<Department> UpdateDepartmentAsync(int departmentId, Department changes, CancellationToken cancellationToken = default);

    /// <summary>
    /// Удаляет подразделение.
    /// </summary>
    Task DeleteDepartmentAsync(int departmentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Добавляет должность.
    /// </summary>
    Task<Position> CreatePositionAsync(Position position, CancellationToken cancellationToken = default);

    /// <summary>
    /// Изменяет должность.
    /// </summary>
    Task<Position> UpdatePositionAsync(int positionId, Position changes, CancellationToken cancellationToken = default);

    /// <summary>
    /// Удаляет должность.
    /// </summary>
    Task DeletePositionAsync(int positionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Назначает пользователя на должность и возвращает сохранённое назначение с пользователем.
    /// </summary>
    Task<PositionAssignment> AssignAsync(PositionAssignment assignment, CancellationToken cancellationToken = default);

    /// <summary>
    /// Снимает пользователя с должности.
    /// </summary>
    Task ReleaseAsync(int assignmentId, CancellationToken cancellationToken = default);
}
