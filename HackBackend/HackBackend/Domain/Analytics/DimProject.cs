namespace Domain.Analytics;

/// <summary>
/// Проект, внутри которого лежат редакции документа.
/// </summary>
public class DimProject
{
    /// <summary>
    /// Ключ проекта в аналитической базе.
    /// </summary>
    public int ProjectId { get; set; }

    /// <summary>
    /// Владелец в рабочей базе. Внешней связи нет: это другая база.
    /// </summary>
    public int OwnerUserId { get; set; }

    /// <summary>
    /// Название проекта.
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Когда проект появился, UTC.
    /// </summary>
    public DateTime OpenedAt { get; set; }
}
