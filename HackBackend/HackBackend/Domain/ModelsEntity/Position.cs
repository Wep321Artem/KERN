namespace Domain.ModelsEntity;

/// <summary>
/// Должность в подразделении. Родительская должность — следующий шаг проверки документа.
/// </summary>
public class Position
{
    /// <summary>
    /// Идентификатор должности.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Подразделение, в котором находится должность.
    /// </summary>
    public int DepartmentId { get; set; }

    /// <summary>
    /// Подразделение.
    /// </summary>
    public Department Department { get; set; } = null!;

    /// <summary>
    /// Должность, которой эта подчиняется. Пусто у верхней должности структуры.
    /// </summary>
    public int? ParentPositionId { get; set; }

    /// <summary>
    /// Вышестоящая должность.
    /// </summary>
    public Position? Parent { get; set; }

    /// <summary>
    /// Подчинённые должности.
    /// </summary>
    public ICollection<Position> Subordinates { get; set; } = [];

    /// <summary>
    /// Название должности.
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Порядок среди должностей одного подразделения.
    /// </summary>
    public int SortOrder { get; set; }

    /// <summary>
    /// Кто занимает или занимал эту должность.
    /// </summary>
    public ICollection<PositionAssignment> Assignments { get; set; } = [];
}
