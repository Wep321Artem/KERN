using Domain.ModelsEntity;

namespace Application.RepositoryAbstruct;

/// <summary>
/// Хранение организационных структур, подразделений, должностей и назначений.
/// </summary>
public interface IOrganizationStructureRepository
{
    /// <summary>
    /// Возвращает все структуры без дерева.
    /// </summary>
    Task<List<Organization>> ListOrganizationsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает структуру с подразделениями, должностями и действующими назначениями.
    /// </summary>
    Task<Organization?> GetOrganizationWithStructureAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Добавляет структуру.
    /// </summary>
    Task AddOrganizationAsync(Organization organization, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает отслеживаемую структуру.
    /// </summary>
    Task<Organization?> GetOrganizationAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Проверяет, есть ли у структуры подразделения.
    /// </summary>
    Task<bool> HasDepartmentsAsync(int organizationId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Удаляет пустую структуру.
    /// </summary>
    void RemoveOrganization(Organization organization);

    /// <summary>
    /// Возвращает подразделения структуры.
    /// </summary>
    Task<List<Department>> ListDepartmentsAsync(int organizationId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает отслеживаемое подразделение.
    /// </summary>
    Task<Department?> GetDepartmentAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Добавляет подразделение.
    /// </summary>
    Task AddDepartmentAsync(Department department, CancellationToken cancellationToken = default);

    /// <summary>
    /// Проверяет, есть ли вложенные подразделения.
    /// </summary>
    Task<bool> HasChildDepartmentsAsync(int departmentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Проверяет, есть ли должности в подразделении.
    /// </summary>
    Task<bool> HasPositionsAsync(int departmentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Удаляет подразделение.
    /// </summary>
    void RemoveDepartment(Department department);

    /// <summary>
    /// Возвращает должности структуры вместе с подразделением.
    /// </summary>
    Task<List<Position>> ListPositionsAsync(int organizationId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает отслеживаемую должность с подразделением.
    /// </summary>
    Task<Position?> GetPositionAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Добавляет должность.
    /// </summary>
    Task AddPositionAsync(Position position, CancellationToken cancellationToken = default);

    /// <summary>
    /// Проверяет, есть ли подчинённые должности.
    /// </summary>
    Task<bool> HasSubordinatePositionsAsync(int positionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Проверяет, есть ли действующие назначения.
    /// </summary>
    Task<bool> HasActiveAssignmentsAsync(int positionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Удаляет должность.
    /// </summary>
    void RemovePosition(Position position);

    /// <summary>
    /// Проверяет, существует ли пользователь.
    /// </summary>
    Task<bool> UserExistsAsync(int userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ищет действующее назначение этого пользователя на должность.
    /// </summary>
    Task<PositionAssignment?> GetActiveAssignmentAsync(int positionId, int userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает действующие назначения пользователя.
    /// </summary>
    Task<List<PositionAssignment>> ListActiveAssignmentsAsync(int userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Добавляет назначение.
    /// </summary>
    Task AddAssignmentAsync(PositionAssignment assignment, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает назначение.
    /// </summary>
    Task<PositionAssignment?> GetAssignmentAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Сохраняет изменения.
    /// </summary>
    Task SaveAsync(CancellationToken cancellationToken = default);
}
