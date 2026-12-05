namespace Domain.Analytics;

/// <summary>
/// Один прогон проверки редакции.
/// </summary>
public class FactCheck
{
    /// <summary>
    /// Ключ прогона.
    /// </summary>
    public int CheckId { get; set; }

    /// <summary>
    /// Редакция, которую проверяли.
    /// </summary>
    public int VersionId { get; set; }

    /// <summary>
    /// Когда прогон закончился, UTC.
    /// </summary>
    public DateTime CheckedAt { get; set; }

    /// <summary>
    /// Кто считал: rules, model или both.
    /// </summary>
    public string Checker { get; set; } = string.Empty;

    /// <summary>
    /// Состояние модели: ok, unavailable или not_used.
    /// </summary>
    public string ModelStatus { get; set; } = string.Empty;

    /// <summary>
    /// Число замечаний.
    /// </summary>
    public int FindingCount { get; set; }

    /// <summary>
    /// Число критичных замечаний.
    /// </summary>
    public int CriticalCount { get; set; }

    /// <summary>
    /// Было ли хотя бы одно замечание.
    /// </summary>
    public bool HasFinding { get; set; }

    /// <summary>
    /// Было ли критичное замечание.
    /// </summary>
    public bool HasCritical { get; set; }
}
