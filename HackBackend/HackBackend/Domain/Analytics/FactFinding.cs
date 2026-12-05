namespace Domain.Analytics;

/// <summary>
/// Одно замечание прогона проверки.
/// </summary>
public class FactFinding
{
    /// <summary>
    /// Ключ замечания.
    /// </summary>
    public int FindingId { get; set; }

    /// <summary>
    /// Прогон.
    /// </summary>
    public int CheckId { get; set; }

    /// <summary>
    /// Код вида ошибки: spelling, font, margin, amount и другие.
    /// </summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>
    /// Важность: info, warn или critical.
    /// </summary>
    public string Severity { get; set; } = string.Empty;

    /// <summary>
    /// Источник: browser, rules или model.
    /// </summary>
    public string Source { get; set; } = string.Empty;

    /// <summary>
    /// Текст замечания.
    /// </summary>
    public string Message { get; set; } = string.Empty;
}
