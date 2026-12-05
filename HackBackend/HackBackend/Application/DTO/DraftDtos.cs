namespace Application.DTO;

/// <summary>
/// Текущий черновик пользователя.
/// </summary>
public class DraftDto
{
    /// <summary>
    /// Имя файла в редакторе.
    /// </summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>
    /// Разобранная разметка страниц.
    /// </summary>
    public string Html { get; set; } = string.Empty;

    /// <summary>
    /// Момент последнего сохранения в UTC.
    /// </summary>
    public DateTime UpdatedAt { get; set; }
}

/// <summary>
/// Сохранение текущего черновика.
/// </summary>
public class SaveDraftDto
{
    /// <summary>
    /// Имя файла в редакторе.
    /// </summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>
    /// Разобранная разметка страниц.
    /// </summary>
    public string Html { get; set; } = string.Empty;
}
