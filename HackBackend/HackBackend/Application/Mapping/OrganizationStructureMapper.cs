using Application.DTO;
using Domain.ModelsEntity;

namespace Application.Mapping;

/// <summary>
/// Перевод организационной структуры между моделями и DTO.
/// </summary>
public static class OrganizationStructureMapper
{
    /// <summary>
    /// Собирает новую структуру из входных данных.
    /// </summary>
    public static Organization ToModel(CreateOrganizationDto request) => new()
    {
        Name = Clean(request.Name) ?? string.Empty,
        Description = Clean(request.Description)
    };

    /// <summary>
    /// Собирает изменения структуры.
    /// </summary>
    public static Organization ToModel(UpdateOrganizationDto request) => new()
    {
        Name = Clean(request.Name) ?? string.Empty,
        Description = Clean(request.Description),
        IsActive = request.IsActive
    };

    /// <summary>
    /// Собирает новое подразделение.
    /// </summary>
    public static Department ToModel(int organizationId, CreateDepartmentDto request) => new()
    {
        OrganizationId = organizationId,
        Name = Clean(request.Name) ?? string.Empty,
        ParentDepartmentId = request.ParentDepartmentId,
        SortOrder = request.SortOrder
    };

    /// <summary>
    /// Собирает изменения подразделения.
    /// </summary>
    public static Department ToModel(UpdateDepartmentDto request) => new()
    {
        Name = Clean(request.Name) ?? string.Empty,
        ParentDepartmentId = request.ParentDepartmentId,
        SortOrder = request.SortOrder
    };

    /// <summary>
    /// Собирает новую должность.
    /// </summary>
    public static Position ToModel(int departmentId, CreatePositionDto request) => new()
    {
        DepartmentId = departmentId,
        Title = Clean(request.Title) ?? string.Empty,
        ParentPositionId = request.ParentPositionId,
        SortOrder = request.SortOrder
    };

    /// <summary>
    /// Собирает изменения должности.
    /// </summary>
    public static Position ToModel(UpdatePositionDto request) => new()
    {
        Title = Clean(request.Title) ?? string.Empty,
        DepartmentId = request.DepartmentId,
        ParentPositionId = request.ParentPositionId,
        SortOrder = request.SortOrder
    };

    /// <summary>
    /// Собирает назначение.
    /// </summary>
    public static PositionAssignment ToModel(int positionId, AssignPositionDto request) => new()
    {
        PositionId = positionId,
        UserId = request.UserId,
        IsPrimary = request.IsPrimary
    };

    /// <summary>
    /// Краткая карточка структуры.
    /// </summary>
    public static OrganizationDto ToDto(Organization organization) => new()
    {
        Id = organization.Id,
        Name = organization.Name,
        Description = organization.Description,
        IsActive = organization.IsActive
    };

    /// <summary>
    /// Дерево структуры.
    /// </summary>
    public static OrganizationTreeDto ToTree(Organization organization) => new()
    {
        Id = organization.Id,
        Name = organization.Name,
        Description = organization.Description,
        IsActive = organization.IsActive,
        Departments = BuildDepartmentTree(organization.Departments)
    };

    /// <summary>
    /// Узел подразделения.
    /// </summary>
    public static DepartmentNodeDto ToDto(Department department) => new()
    {
        Id = department.Id,
        Name = department.Name,
        ParentDepartmentId = department.ParentDepartmentId,
        SortOrder = department.SortOrder,
        Positions = department.Positions.Select(ToDto).ToList()
    };

    /// <summary>
    /// Должность и её действующие назначения.
    /// </summary>
    public static PositionDto ToDto(Position position) => new()
    {
        Id = position.Id,
        Title = position.Title,
        DepartmentId = position.DepartmentId,
        ParentPositionId = position.ParentPositionId,
        SortOrder = position.SortOrder,
        Assignments = position.Assignments
            .Where(assignment => assignment.ReleasedAt == null)
            .Select(ToDto)
            .ToList()
    };

    /// <summary>
    /// Назначение пользователя.
    /// </summary>
    public static PositionAssignmentDto ToDto(PositionAssignment assignment) => new()
    {
        Id = assignment.Id,
        UserId = assignment.UserId,
        UserName = assignment.User?.Name ?? string.Empty,
        Email = assignment.User?.Email ?? string.Empty,
        IsPrimary = assignment.IsPrimary,
        AssignedAt = assignment.AssignedAt
    };

    private static List<DepartmentNodeDto> BuildDepartmentTree(IEnumerable<Department> departments)
    {
        var nodes = departments.ToDictionary(department => department.Id, ToDto);
        var roots = new List<DepartmentNodeDto>();

        foreach (var department in departments)
        {
            if (department.ParentDepartmentId is int parentId && nodes.TryGetValue(parentId, out var parent))
                parent.Children.Add(nodes[department.Id]);
            else
                roots.Add(nodes[department.Id]);
        }

        SortDepartments(roots);
        return roots;
    }

    private static void SortDepartments(List<DepartmentNodeDto> departments)
    {
        departments.Sort((left, right) =>
        {
            var order = left.SortOrder.CompareTo(right.SortOrder);
            return order != 0 ? order : string.Compare(left.Name, right.Name, StringComparison.OrdinalIgnoreCase);
        });

        foreach (var department in departments)
        {
            department.Positions.Sort((left, right) =>
            {
                var order = left.SortOrder.CompareTo(right.SortOrder);
                return order != 0 ? order : string.Compare(left.Title, right.Title, StringComparison.OrdinalIgnoreCase);
            });
            SortDepartments(department.Children);
        }
    }

    private static string? Clean(string? value)
    {
        var text = value?.Trim();
        return string.IsNullOrEmpty(text) ? null : text;
    }
}
