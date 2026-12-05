namespace Domain.ModelsEntity;

/// <summary>
/// Подразделение внутри организационной структуры. Родитель задаёт место в дереве.
/// </summary>
public class Department
{
    /// <summary>
    /// Идентификатор подразделения.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Структура, которой принадлежит подразделение.
    /// </summary>
    public int OrganizationId { get; set; }

    /// <summary>
    /// Структура.
    /// </summary>
    public Organization Organization { get; set; } = null!;

    /// <summary>
    /// Вышестоящее подразделение. Пусто только у корня структуры.
    /// </summary>
    public int? ParentDepartmentId { get; set; }

    /// <summary>
    /// Вышестоящее подразделение.
    /// </summary>
    public Department? Parent { get; set; }

    /// <summary>
    /// Вложенные подразделения.
    /// </summary>
    public ICollection<Department> Children { get; set; } = [];

    /// <summary>
    /// Название подразделения.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Порядок среди соседей с тем же родителем.
    /// </summary>
    public int SortOrder { get; set; }

    /// <summary>
    /// Должности подразделения.
    /// </summary>
    public ICollection<Position> Positions { get; set; } = [];
}
