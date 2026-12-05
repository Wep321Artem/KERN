namespace Domain.Analytics;

/// <summary>
/// Решение человека по редакции: передать, замечание или возврат.
/// </summary>
public class FactDecision
{
    /// <summary>
    /// Ключ решения.
    /// </summary>
    public int DecisionId { get; set; }

    /// <summary>
    /// Проект.
    /// </summary>
    public int ProjectId { get; set; }

    /// <summary>
    /// Редакция, которую рассматривали.
    /// </summary>
    public int VersionId { get; set; }

    /// <summary>
    /// Кто решил. Пользователь рабочей базы, без внешней связи.
    /// </summary>
    public int UserId { get; set; }

    /// <summary>
    /// Роль на схеме маршрута. Идентификатор строковый, без внешней связи.
    /// </summary>
    public string? RouteRoleId { get; set; }

    /// <summary>
    /// Когда решили, UTC.
    /// </summary>
    public DateTime DecidedAt { get; set; }

    /// <summary>
    /// pass, reject или return.
    /// </summary>
    public string Decision { get; set; } = string.Empty;
}
