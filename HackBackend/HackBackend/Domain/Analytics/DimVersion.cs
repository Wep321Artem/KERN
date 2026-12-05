namespace Domain.Analytics;

/// <summary>
/// Одна сохранённая редакция проекта.
/// </summary>
public class DimVersion
{
    /// <summary>
    /// Ключ редакции.
    /// </summary>
    public int VersionId { get; set; }

    /// <summary>
    /// Проект.
    /// </summary>
    public int ProjectId { get; set; }

    /// <summary>
    /// Карточка в рабочей базе. Внешней связи нет.
    /// </summary>
    public int SourceDocumentId { get; set; }

    /// <summary>
    /// Номер редакции внутри проекта, начиная с 1.
    /// </summary>
    public int VersionNo { get; set; }

    /// <summary>
    /// Имя файла.
    /// </summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>
    /// Отпечаток файла, чтобы не заводить ту же редакцию повторно.
    /// </summary>
    public string FileHash { get; set; } = string.Empty;

    /// <summary>
    /// Когда редакция сохранена, UTC.
    /// </summary>
    public DateTime CreatedAt { get; set; }
}
