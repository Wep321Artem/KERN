namespace Application.DTO;

/// <summary>
/// Карточка документа, сохранённая для поиска по маркерам.
/// </summary>
public class DocumentMarkerDto
{
    /// <summary>
    /// Идентификатор карточки.
    /// </summary>
    public int Id { get; set; }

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
    /// Вид акта.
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
    /// Отметка идентичного файла.
    /// </summary>
    public string? IdenticalFileHash { get; set; }

    /// <summary>
    /// Первые строки документа.
    /// </summary>
    public string? OpeningLines { get; set; }

    /// <summary>
    /// Отметка о сверке шапки.
    /// </summary>
    public string? HeaderCheckNote { get; set; }

    /// <summary>
    /// Момент создания карточки в UTC.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Состояние карточки: review или checked.
    /// </summary>
    public string Status { get; set; } = string.Empty;
}

/// <summary>
/// Строка списка документов текущего пользователя.
/// </summary>
public class DocumentListItemDto
{
    /// <summary>
    /// Идентификатор карточки.
    /// </summary>
    public int Id { get; set; }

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
    /// Момент создания карточки в UTC.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Состояние карточки: review или checked.
    /// </summary>
    public string Status { get; set; } = string.Empty;
}

/// <summary>
/// PDF, который можно отдать клиенту.
/// </summary>
public class DocumentFileContentDto
{
    /// <summary>
    /// Имя файла.
    /// </summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>
    /// Содержимое PDF.
    /// </summary>
    public byte[] Content { get; set; } = [];
}

/// <summary>
/// Данные для добавления карточки документа.
/// </summary>
public class CreateDocumentMarkerDto
{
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
    /// Вид акта.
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
    /// Отметка идентичного файла.
    /// </summary>
    public string? IdenticalFileHash { get; set; }

    /// <summary>
    /// Первые строки документа.
    /// </summary>
    public string? OpeningLines { get; set; }

    /// <summary>
    /// Отметка о сверке шапки.
    /// </summary>
    public string? HeaderCheckNote { get; set; }
}
