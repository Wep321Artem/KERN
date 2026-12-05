namespace Domain.ModelsEntity;

/// <summary>
/// Карточка документа для поиска по маркерам. Значения свободные, без фиксированных справочников.
/// </summary>
public class DocumentMarker
{
    /// <summary>
    /// Идентификатор карточки.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Владелец карточки.
    /// </summary>
    public int UserId { get; set; }

    /// <summary>
    /// Владелец карточки.
    /// </summary>
    public User User { get; set; } = null!;

    /// <summary>
    /// Имя файла.
    /// </summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>
    /// Число страниц PDF.
    /// </summary>
    public int PdfPageCount { get; set; }

    /// <summary>
    /// Способ чтения файла.
    /// </summary>
    public string? ReadingMethod { get; set; }

    /// <summary>
    /// Форма файла.
    /// </summary>
    public string? FileForm { get; set; }

    /// <summary>
    /// Уровень акта.
    /// </summary>
    public string? ActLevel { get; set; }

    /// <summary>
    /// Орган или должностное лицо в шапке.
    /// </summary>
    public string? HeaderAuthority { get; set; }

    /// <summary>
    /// Вид акта, как он указан в самом документе.
    /// </summary>
    public string? ActType { get; set; }

    /// <summary>
    /// Возможный блок подписи на первой странице.
    /// </summary>
    public string? FirstPageSignature { get; set; }

    /// <summary>
    /// Фрагмент возможного поручения.
    /// </summary>
    public string? InstructionFragment { get; set; }

    /// <summary>
    /// Фрагмент указания на составителя.
    /// </summary>
    public string? CompilerFragment { get; set; }

    /// <summary>
    /// Контекст упоминания начальника отдела.
    /// </summary>
    public string? DepartmentHeadMention { get; set; }

    /// <summary>
    /// Отметка идентичного файла, SHA-256 или другое произвольное значение.
    /// </summary>
    public string? IdenticalFileHash { get; set; }

    /// <summary>
    /// Первые строки документа, основание.
    /// </summary>
    public string? OpeningLines { get; set; }

    /// <summary>
    /// Отметка, что шапку нужно сверить. Пусто, если сверка не требуется.
    /// </summary>
    public string? HeaderCheckNote { get; set; }

    /// <summary>
    /// Момент создания карточки в UTC.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Состояние карточки: review или checked.
    /// </summary>
    public string Status { get; set; } = DocumentStatuses.Review;

    /// <summary>
    /// Файл PDF, если карточку создали загрузкой файла.
    /// </summary>
    public DocumentFile? File { get; set; }

    /// <summary>
    /// Последняя проверка комплекта.
    /// </summary>
    public DocumentCheck? Check { get; set; }
}
