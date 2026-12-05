namespace Domain.ModelsEntity;

/// <summary>
/// Один черновик Word на пользователя. Хранится уже разобранная разметка, не исходный docx.
/// </summary>
public class Draft
{
    /// <summary>
    /// Идентификатор черновика.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Владелец черновика.
    /// </summary>
    public int UserId { get; set; }

    /// <summary>
    /// Владелец черновика.
    /// </summary>
    public User User { get; set; } = null!;

    /// <summary>
    /// Имя файла, которое показывает редактор.
    /// </summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>
    /// Разметка страниц черновика.
    /// </summary>
    public string Html { get; set; } = string.Empty;

    /// <summary>
    /// Момент последнего сохранения в UTC.
    /// </summary>
    public DateTime UpdatedAt { get; set; }
}
