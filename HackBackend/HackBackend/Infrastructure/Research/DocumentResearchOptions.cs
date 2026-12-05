namespace Infrastructure.Research;

/// <summary>
/// Настройки ночной сверки файлов датасета с таблицей DocumentMarkers.
/// </summary>
public class DocumentResearchOptions
{
    /// <summary>
    /// Имя секции в конфигурации.
    /// </summary>
    public const string SectionName = "DocumentResearch";

    /// <summary>
    /// Папка с файлами датасета. Пустое значение отключает обход диска.
    /// </summary>
    public string DatasetFolder { get; set; } = string.Empty;

    /// <summary>
    /// Абсолютный адрес API, который по списку имён возвращает карточки DocumentMarker.
    /// Адрес оставлен пустым: пока он пуст, запрос не отправляется.
    /// </summary>
    public string ApiUrl { get; set; } = string.Empty;
}
