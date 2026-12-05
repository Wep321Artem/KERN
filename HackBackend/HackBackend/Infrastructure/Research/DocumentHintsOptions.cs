namespace Infrastructure.Research;

/// <summary>
/// Подсказки «Умного Т9» от КантДока.
/// </summary>
public class DocumentHintsOptions
{
    /// <summary>
    /// Имя секции.
    /// </summary>
    public const string SectionName = "DocumentHints";

    /// <summary>
    /// Адрес КантДока без пути. Пустой адрес отключает подсказки.
    /// </summary>
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>
    /// Сколько последних символов черновика уходит в поиск.
    /// </summary>
    public int QueryChars { get; set; } = 500;

    /// <summary>
    /// Ожидание поиска. Подсказка, пришедшая позже, пользователю уже не нужна.
    /// </summary>
    public int SuggestTimeoutSeconds { get; set; } = 5;

    /// <summary>
    /// Ожидание адаптации через qwen2.5:7b.
    /// </summary>
    public int AdaptTimeoutSeconds { get; set; } = 130;
}
