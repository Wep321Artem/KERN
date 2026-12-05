namespace Domain.Analytics;

/// <summary>
/// Тематическая метка акта. У прогона одна метка может быть основной.
/// </summary>
public class FactTopic
{
    /// <summary>
    /// Ключ метки.
    /// </summary>
    public int TopicId { get; set; }

    /// <summary>
    /// Прогон, который прочитал акт.
    /// </summary>
    public int CheckId { get; set; }

    /// <summary>
    /// Направление, например ЖКХ или кадры.
    /// </summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>
    /// Основное направление акта. Оно нужно для концентрации тем.
    /// </summary>
    public bool IsPrimary { get; set; }
}
