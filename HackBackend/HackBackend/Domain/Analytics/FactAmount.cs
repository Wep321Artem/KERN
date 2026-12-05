namespace Domain.Analytics;

/// <summary>
/// Одна денежная сумма акта. Цифры и пропись хранятся одной строкой.
/// </summary>
public class FactAmount
{
    /// <summary>
    /// Ключ суммы.
    /// </summary>
    public int AmountId { get; set; }

    /// <summary>
    /// Прогон.
    /// </summary>
    public int CheckId { get; set; }

    /// <summary>
    /// Имя PDF, в котором названа сумма.
    /// </summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>
    /// Величина.
    /// </summary>
    public decimal Value { get; set; }

    /// <summary>
    /// Валюта.
    /// </summary>
    public string Currency { get; set; } = string.Empty;

    /// <summary>
    /// Назначение суммы.
    /// </summary>
    public string Purpose { get; set; } = string.Empty;
}
