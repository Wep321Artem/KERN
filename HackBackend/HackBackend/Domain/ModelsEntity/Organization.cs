namespace Domain.ModelsEntity;

/// <summary>
/// Отдельная организационная структура. У каждой своё дерево подразделений.
/// </summary>
public class Organization
{
    /// <summary>
    /// Идентификатор структуры.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Название структуры.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Пояснение для администратора.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Структура доступна для новых назначений.
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Дата создания в UTC.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Подразделения этой структуры.
    /// </summary>
    public ICollection<Department> Departments { get; set; } = [];
}
