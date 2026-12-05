using Application.RepositoryAbstruct;
using Application.ServicesAbstractions;
using Domain.Exceptions;
using Domain.ModelsEntity;

namespace Application.Services.OrganizationStructure;

/// <summary>
/// Собирает дерево подразделений и должностей и сажает на них пользователей.
/// </summary>
public class OrganizationStructureService(IOrganizationStructureRepository repository) : IOrganizationStructureService
{
    /// <summary>
    /// Возвращает список структур.
    /// </summary>
    public Task<List<Organization>> ListAsync(CancellationToken cancellationToken = default)
        => repository.ListOrganizationsAsync(cancellationToken);

    /// <summary>
    /// Возвращает дерево структуры.
    /// </summary>
    public async Task<Organization> GetAsync(int organizationId, CancellationToken cancellationToken = default)
        => await repository.GetOrganizationWithStructureAsync(organizationId, cancellationToken)
            ?? throw new KeyNotFoundException("Организационная структура не найдена.");

    /// <summary>
    /// Создаёт пустую организационную структуру.
    /// </summary>
    public async Task<Organization> CreateOrganizationAsync(Organization organization, CancellationToken cancellationToken = default)
    {
        organization.Name = RequireName(organization.Name, "Укажите название структуры.");
        organization.Description = Clean(organization.Description);
        organization.IsActive = true;
        organization.CreatedAt = DateTime.UtcNow;

        await repository.AddOrganizationAsync(organization, cancellationToken);
        await repository.SaveAsync(cancellationToken);
        return organization;
    }

    /// <summary>
    /// Меняет название, описание и активность структуры.
    /// </summary>
    public async Task<Organization> UpdateOrganizationAsync(int organizationId, Organization changes, CancellationToken cancellationToken = default)
    {
        var organization = await repository.GetOrganizationAsync(organizationId, cancellationToken)
            ?? throw new KeyNotFoundException("Организационная структура не найдена.");

        organization.Name = RequireName(changes.Name, "Укажите название структуры.");
        organization.Description = Clean(changes.Description);
        organization.IsActive = changes.IsActive;
        await repository.SaveAsync(cancellationToken);
        return organization;
    }

    /// <summary>
    /// Удаляет структуру, в которой ещё нет подразделений.
    /// </summary>
    public async Task DeleteOrganizationAsync(int organizationId, CancellationToken cancellationToken = default)
    {
        var organization = await repository.GetOrganizationAsync(organizationId, cancellationToken)
            ?? throw new KeyNotFoundException("Организационная структура не найдена.");

        if (await repository.HasDepartmentsAsync(organizationId, cancellationToken))
            throw new ArgumentException("Сначала удалите подразделения этой структуры.");

        repository.RemoveOrganization(organization);
        await repository.SaveAsync(cancellationToken);
    }

    /// <summary>
    /// Добавляет подразделение в дерево структуры.
    /// </summary>
    public async Task<Department> CreateDepartmentAsync(Department department, CancellationToken cancellationToken = default)
    {
        var organization = await repository.GetOrganizationAsync(department.OrganizationId, cancellationToken)
            ?? throw new KeyNotFoundException("Организационная структура не найдена.");

        if (!organization.IsActive)
            throw new ArgumentException("Структура отключена. Новые подразделения в неё добавлять нельзя.");

        var departments = await repository.ListDepartmentsAsync(department.OrganizationId, cancellationToken);
        EnsureParentDepartment(departments, department.ParentDepartmentId, departmentId: null);

        department.Name = RequireName(department.Name, "Укажите название подразделения.");
        await repository.AddDepartmentAsync(department, cancellationToken);
        await repository.SaveAsync(cancellationToken);
        return department;
    }

    /// <summary>
    /// Переименовывает подразделение или переносит его к другому родителю.
    /// </summary>
    public async Task<Department> UpdateDepartmentAsync(int departmentId, Department changes, CancellationToken cancellationToken = default)
    {
        var department = await repository.GetDepartmentAsync(departmentId, cancellationToken)
            ?? throw new KeyNotFoundException("Подразделение не найдено.");

        var departments = await repository.ListDepartmentsAsync(department.OrganizationId, cancellationToken);
        EnsureParentDepartment(departments, changes.ParentDepartmentId, department.Id);

        department.Name = RequireName(changes.Name, "Укажите название подразделения.");
        department.ParentDepartmentId = changes.ParentDepartmentId;
        department.SortOrder = changes.SortOrder;
        await repository.SaveAsync(cancellationToken);
        return department;
    }

    /// <summary>
    /// Удаляет подразделение без детей и без должностей.
    /// </summary>
    public async Task DeleteDepartmentAsync(int departmentId, CancellationToken cancellationToken = default)
    {
        var department = await repository.GetDepartmentAsync(departmentId, cancellationToken)
            ?? throw new KeyNotFoundException("Подразделение не найдено.");

        if (await repository.HasChildDepartmentsAsync(departmentId, cancellationToken))
            throw new ArgumentException("Сначала удалите вложенные подразделения.");

        if (await repository.HasPositionsAsync(departmentId, cancellationToken))
            throw new ArgumentException("Сначала удалите должности подразделения.");

        repository.RemoveDepartment(department);
        await repository.SaveAsync(cancellationToken);
    }

    /// <summary>
    /// Добавляет должность в подразделение.
    /// </summary>
    public async Task<Position> CreatePositionAsync(Position position, CancellationToken cancellationToken = default)
    {
        var department = await repository.GetDepartmentAsync(position.DepartmentId, cancellationToken)
            ?? throw new KeyNotFoundException("Подразделение не найдено.");

        var positions = await repository.ListPositionsAsync(department.OrganizationId, cancellationToken);
        EnsureParentPosition(positions, position.ParentPositionId, positionId: null, department.OrganizationId);

        position.Title = RequireName(position.Title, "Укажите название должности.");
        await repository.AddPositionAsync(position, cancellationToken);
        await repository.SaveAsync(cancellationToken);
        return position;
    }

    /// <summary>
    /// Переименовывает должность, переносит её или меняет вышестоящую должность.
    /// </summary>
    public async Task<Position> UpdatePositionAsync(int positionId, Position changes, CancellationToken cancellationToken = default)
    {
        var position = await repository.GetPositionAsync(positionId, cancellationToken)
            ?? throw new KeyNotFoundException("Должность не найдена.");

        var department = await repository.GetDepartmentAsync(changes.DepartmentId, cancellationToken)
            ?? throw new ArgumentException("Подразделение не найдено.");

        if (department.OrganizationId != position.Department.OrganizationId)
            throw new ArgumentException("Должность можно переносить только внутри своей структуры.");

        var positions = await repository.ListPositionsAsync(position.Department.OrganizationId, cancellationToken);
        EnsureParentPosition(positions, changes.ParentPositionId, position.Id, position.Department.OrganizationId);

        position.Title = RequireName(changes.Title, "Укажите название должности.");
        position.DepartmentId = changes.DepartmentId;
        position.ParentPositionId = changes.ParentPositionId;
        position.SortOrder = changes.SortOrder;
        await repository.SaveAsync(cancellationToken);
        return position;
    }

    /// <summary>
    /// Удаляет должность без подчинённых и без действующих назначений.
    /// </summary>
    public async Task DeletePositionAsync(int positionId, CancellationToken cancellationToken = default)
    {
        var position = await repository.GetPositionAsync(positionId, cancellationToken)
            ?? throw new KeyNotFoundException("Должность не найдена.");

        if (await repository.HasSubordinatePositionsAsync(positionId, cancellationToken))
            throw new ArgumentException("Сначала уберите подчинённые должности.");

        if (await repository.HasActiveAssignmentsAsync(positionId, cancellationToken))
            throw new ArgumentException("Сначала снимите людей с этой должности.");

        repository.RemovePosition(position);
        await repository.SaveAsync(cancellationToken);
    }

    /// <summary>
    /// Назначает пользователя на должность.
    /// </summary>
    public async Task<PositionAssignment> AssignAsync(PositionAssignment assignment, CancellationToken cancellationToken = default)
    {
        var position = await repository.GetPositionAsync(assignment.PositionId, cancellationToken)
            ?? throw new KeyNotFoundException("Должность не найдена.");

        if (!await repository.UserExistsAsync(assignment.UserId, cancellationToken))
            throw new ArgumentException("Пользователь не найден.");

        if (await repository.GetActiveAssignmentAsync(position.Id, assignment.UserId, cancellationToken) is not null)
            throw new DuplicateEntityException("Этот пользователь уже занимает эту должность.");

        if (assignment.IsPrimary)
            await ClearPrimaryAsync(assignment.UserId, cancellationToken);

        assignment.PositionId = position.Id;
        assignment.AssignedAt = DateTime.UtcNow;
        await repository.AddAssignmentAsync(assignment, cancellationToken);
        await repository.SaveAsync(cancellationToken);

        return await repository.GetAssignmentAsync(assignment.Id, cancellationToken)
            ?? throw new InvalidOperationException("Назначение не сохранилось.");
    }

    /// <summary>
    /// Снимает пользователя с должности и сохраняет запись в истории.
    /// </summary>
    public async Task ReleaseAsync(int assignmentId, CancellationToken cancellationToken = default)
    {
        var assignment = await repository.GetAssignmentAsync(assignmentId, cancellationToken)
            ?? throw new KeyNotFoundException("Назначение не найдено.");

        if (assignment.ReleasedAt is not null)
            throw new ArgumentException("Назначение уже закрыто.");

        assignment.ReleasedAt = DateTime.UtcNow;
        await repository.SaveAsync(cancellationToken);
    }

    /// <summary>
    /// Снимает признак основного места с других действующих назначений.
    /// </summary>
    private async Task ClearPrimaryAsync(int userId, CancellationToken cancellationToken)
    {
        var assignments = await repository.ListActiveAssignmentsAsync(userId, cancellationToken);
        foreach (var assignment in assignments)
            assignment.IsPrimary = false;
    }

    /// <summary>
    /// Проверяет, что родитель подразделения есть в той же структуре и не создаёт цикл.
    /// </summary>
    private static void EnsureParentDepartment(List<Department> departments, int? parentId, int? departmentId)
    {
        if (parentId is null)
            return;

        if (parentId == departmentId)
            throw new ArgumentException("Подразделение не может подчиняться само себе.");

        if (departments.All(department => department.Id != parentId))
            throw new ArgumentException("Вышестоящее подразделение не найдено в этой структуре.");

        if (departmentId is int id && CreatesCycle(departments.Select(department => (department.Id, department.ParentDepartmentId)), id, parentId.Value))
            throw new ArgumentException("Так подразделение окажется внутри собственного поддерева.");
    }

    /// <summary>
    /// Проверяет, что вышестоящая должность есть в той же структуре и не создаёт цикл.
    /// </summary>
    private static void EnsureParentPosition(List<Position> positions, int? parentId, int? positionId, int organizationId)
    {
        if (parentId is null)
            return;

        if (parentId == positionId)
            throw new ArgumentException("Должность не может подчиняться сама себе.");

        var parent = positions.FirstOrDefault(position => position.Id == parentId);
        if (parent is null || parent.Department.OrganizationId != organizationId)
            throw new ArgumentException("Вышестоящая должность не найдена в этой структуре.");

        if (positionId is int id && CreatesCycle(positions.Select(position => (position.Id, position.ParentPositionId)), id, parentId.Value))
            throw new ArgumentException("Так должность окажется среди собственных подчинённых.");
    }

    /// <summary>
    /// Поднимается от нового родителя к корню и проверяет, что узел не встречается на этом пути.
    /// </summary>
    private static bool CreatesCycle(IEnumerable<(int Id, int? ParentId)> nodes, int nodeId, int newParentId)
    {
        var parents = nodes.ToDictionary(node => node.Id, node => node.ParentId);
        parents[nodeId] = newParentId;

        var current = (int?)newParentId;
        var seen = new HashSet<int>();
        while (current is int id)
        {
            if (id == nodeId || !seen.Add(id))
                return true;

            if (!parents.TryGetValue(id, out var parent))
                return true;

            current = parent;
        }

        return false;
    }

    /// <summary>
    /// Обрезает пробелы и проверяет, что название не пустое.
    /// </summary>
    private static string RequireName(string? value, string message)
    {
        var name = value?.Trim();
        if (string.IsNullOrEmpty(name))
            throw new ArgumentException(message);

        if (name.Length > 300)
            throw new ArgumentException("Название слишком длинное.");

        return name;
    }

    /// <summary>
    /// Обрезает необязательный текст.
    /// </summary>
    private static string? Clean(string? value)
    {
        var text = value?.Trim();
        return string.IsNullOrEmpty(text) ? null : text;
    }
}
