namespace Infrastructure.Research;

/// <summary>
/// Ночной запуск разбора архива для годового листа.
/// </summary>
public class AnalyticsExtractOptions
{
    /// <summary>
    /// Имя секции.
    /// </summary>
    public const string SectionName = "AnalyticsExtract";

    /// <summary>
    /// Адрес POST КантДока. Пустой адрес отключает задачу.
    /// </summary>
    public string ApiUrl { get; set; } = string.Empty;

    /// <summary>
    /// Сколько новых файлов разбирать за один запуск.
    /// </summary>
    public int Limit { get; set; } = 20;

    /// <summary>
    /// Сколько из них отдать модели. Остальные считаются правилами по тексту индекса.
    /// </summary>
    public int ModelLimit { get; set; } = 5;
}
