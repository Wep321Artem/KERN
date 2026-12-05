namespace Domain.Analytics;

/// <summary>
/// Источник или доля софинансирования.
/// </summary>
public class FactFundingSource
{
    /// <summary>
    /// Ключ источника.
    /// </summary>
    public int FundingSourceId { get; set; }

    /// <summary>
    /// Прогон.
    /// </summary>
    public int CheckId { get; set; }

    /// <summary>
    /// Кто финансирует.
    /// </summary>
    public string Source { get; set; } = string.Empty;

    /// <summary>
    /// Доля, если она указана.
    /// </summary>
    public decimal? Share { get; set; }
}
