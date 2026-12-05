using Application.RepositoryAbstruct;
using Domain.ModelsEntity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

/// <summary>
/// Доступ к конструктору организационной структуры через EF Core.
/// </summary>
public class OrganizationStructureRepository(HackBackendDbContext db) : IOrganizationStructureRepository
{
    /// <summary>
    /// Возвращает структуры по названию.
    /// </summary>
    public Task<List<Organization>> ListOrganizationsAsync(CancellationToken cancellationToken = default)
        => db.Organizations.AsNoTracking().OrderBy(organization => organization.Name).ToListAsync(cancellationToken);

    /// <summary>
    /// Загружает структуру целиком для сборки дерева.
    /// </summary>
    public Task<Organization?> GetOrganizationWithStructureAsync(int id, CancellationToken cancellationToken = default)
        => db.Organizations
            .AsNoTracking()
            .Include(organization => organization.Departments)
                .ThenInclude(department => department.Positions)
                    .ThenInclude(position => position.Assignments.Where(assignment => assignment.ReleasedAt == null))
                        .ThenInclude(assignment => assignment.User)
            .FirstOrDefaultAsync(organization => organization.Id == id, cancellationToken);

    /// <summary>
    /// Добавляет структуру в контекст.
    /// </summary>
    public Task AddOrganizationAsync(Organization organization, CancellationToken cancellationToken = default)
        => db.Organizations.AddAsync(organization, cancellationToken).AsTask();

    /// <summary>
    /// Возвращает отслеживаемую структуру.
    /// </summary>
    public Task<Organization?> GetOrganizationAsync(int id, CancellationToken cancellationToken = default)
        => db.Organizations.FirstOrDefaultAsync(organization => organization.Id == id, cancellationToken);

    /// <summary>
    /// Проверяет наличие подразделений.
    /// </summary>
    public Task<bool> HasDepartmentsAsync(int organizationId, CancellationToken cancellationToken = default)
        => db.Departments.AnyAsync(department => department.OrganizationId == organizationId, cancellationToken);

    /// <summary>
    /// Помечает структуру удалённой.
    /// </summary>
    public void RemoveOrganization(Organization organization) => db.Organizations.Remove(organization);

    /// <summary>
    /// Возвращает подразделения структуры.
    /// </summary>
    public Task<List<Department>> ListDepartmentsAsync(int organizationId, CancellationToken cancellationToken = default)
        => db.Departments.AsNoTracking()
            .Where(department => department.OrganizationId == organizationId)
            .ToListAsync(cancellationToken);

    /// <summary>
    /// Возвращает отслеживаемое подразделение.
    /// </summary>
    public Task<Department?> GetDepartmentAsync(int id, CancellationToken cancellationToken = default)
        => db.Departments.FirstOrDefaultAsync(department => department.Id == id, cancellationToken);

    /// <summary>
    /// Добавляет подразделение в контекст.
    /// </summary>
    public Task AddDepartmentAsync(Department department, CancellationToken cancellationToken = default)
        => db.Departments.AddAsync(department, cancellationToken).AsTask();

    /// <summary>
    /// Проверяет наличие вложенных подразделений.
    /// </summary>
    public Task<bool> HasChildDepartmentsAsync(int departmentId, CancellationToken cancellationToken = default)
        => db.Departments.AnyAsync(department => department.ParentDepartmentId == departmentId, cancellationToken);

    /// <summary>
    /// Проверяет наличие должностей.
    /// </summary>
    public Task<bool> HasPositionsAsync(int departmentId, CancellationToken cancellationToken = default)
        => db.Positions.AnyAsync(position => position.DepartmentId == departmentId, cancellationToken);

    /// <summary>
    /// Помечает подразделение удалённым.
    /// </summary>
    public void RemoveDepartment(Department department) => db.Departments.Remove(department);

    /// <summary>
    /// Возвращает должности структуры.
    /// </summary>
    public Task<List<Position>> ListPositionsAsync(int organizationId, CancellationToken cancellationToken = default)
        => db.Positions.AsNoTracking()
            .Include(position => position.Department)
            .Where(position => position.Department.OrganizationId == organizationId)
            .ToListAsync(cancellationToken);

    /// <summary>
    /// Возвращает отслеживаемую должность с подразделением.
    /// </summary>
    public Task<Position?> GetPositionAsync(int id, CancellationToken cancellationToken = default)
        => db.Positions.Include(position => position.Department)
            .FirstOrDefaultAsync(position => position.Id == id, cancellationToken);

    /// <summary>
    /// Добавляет должность в контекст.
    /// </summary>
    public Task AddPositionAsync(Position position, CancellationToken cancellationToken = default)
        => db.Positions.AddAsync(position, cancellationToken).AsTask();

    /// <summary>
    /// Проверяет наличие подчинённых должностей.
    /// </summary>
    public Task<bool> HasSubordinatePositionsAsync(int positionId, CancellationToken cancellationToken = default)
        => db.Positions.AnyAsync(position => position.ParentPositionId == positionId, cancellationToken);

    /// <summary>
    /// Проверяет наличие действующих назначений.
    /// </summary>
    public Task<bool> HasActiveAssignmentsAsync(int positionId, CancellationToken cancellationToken = default)
        => db.PositionAssignments.AnyAsync(
            assignment => assignment.PositionId == positionId && assignment.ReleasedAt == null,
            cancellationToken);

    /// <summary>
    /// Помечает должность удалённой.
    /// </summary>
    public void RemovePosition(Position position) => db.Positions.Remove(position);

    /// <summary>
    /// Проверяет, есть ли пользователь.
    /// </summary>
    public Task<bool> UserExistsAsync(int userId, CancellationToken cancellationToken = default)
        => db.Users.AnyAsync(user => user.Id == userId, cancellationToken);

    /// <summary>
    /// Ищет действующее назначение пользователя на должность.
    /// </summary>
    public Task<PositionAssignment?> GetActiveAssignmentAsync(int positionId, int userId, CancellationToken cancellationToken = default)
        => db.PositionAssignments.FirstOrDefaultAsync(
            assignment => assignment.PositionId == positionId
                && assignment.UserId == userId
                && assignment.ReleasedAt == null,
            cancellationToken);

    /// <summary>
    /// Возвращает действующие назначения пользователя.
    /// </summary>
    public Task<List<PositionAssignment>> ListActiveAssignmentsAsync(int userId, CancellationToken cancellationToken = default)
        => db.PositionAssignments
            .Where(assignment => assignment.UserId == userId && assignment.ReleasedAt == null)
            .ToListAsync(cancellationToken);

    /// <summary>
    /// Добавляет назначение в контекст.
    /// </summary>
    public Task AddAssignmentAsync(PositionAssignment assignment, CancellationToken cancellationToken = default)
        => db.PositionAssignments.AddAsync(assignment, cancellationToken).AsTask();

    /// <summary>
    /// Возвращает назначение.
    /// </summary>
    public Task<PositionAssignment?> GetAssignmentAsync(int id, CancellationToken cancellationToken = default)
        => db.PositionAssignments
            .Include(assignment => assignment.User)
            .FirstOrDefaultAsync(assignment => assignment.Id == id, cancellationToken);

    /// <summary>
    /// Сохраняет изменения контекста.
    /// </summary>
    public Task SaveAsync(CancellationToken cancellationToken = default)
        => db.SaveChangesAsync(cancellationToken);
}
