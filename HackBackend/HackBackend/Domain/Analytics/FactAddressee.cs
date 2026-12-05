namespace Domain.Analytics;

/// <summary>
/// Адресат поручения, решения или рассылки.
/// </summary>
public class FactAddressee
{
    /// <summary>
    /// Ключ адресата.
    /// </summary>
    public int AddresseeId { get; set; }

    /// <summary>
    /// Прогон.
    /// </summary>
    public int CheckId { get; set; }

    /// <summary>
    /// Как адресат назван в акте.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// ministry, municipality или organization.
    /// </summary>
    public string Audience { get; set; } = string.Empty;

    /// <summary>
    /// Групповое обращение без точного числа получателей.
    /// </summary>
    public bool IsGroup { get; set; }
}
