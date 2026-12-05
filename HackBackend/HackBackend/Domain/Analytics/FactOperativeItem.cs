namespace Domain.Analytics;

/// <summary>
/// Самостоятельное решение в распорядительной части.
/// </summary>
public class FactOperativeItem
{
    /// <summary>
    /// Ключ решения.
    /// </summary>
    public int OperativeItemId { get; set; }

    /// <summary>
    /// Прогон.
    /// </summary>
    public int CheckId { get; set; }

    /// <summary>
    /// provision, assignment, measure_introduced или measure_cancelled.
    /// </summary>
    public string Kind { get; set; } = string.Empty;

    /// <summary>
    /// Формулировка решения.
    /// </summary>
    public string Text { get; set; } = string.Empty;
}
