namespace Application.DTO;

/// <summary>
/// Проверка комплекта одного документа.
/// </summary>
public class DocumentCheckDto
{
    /// <summary>
    /// Карточка, которую проверяли.
    /// </summary>
    public int DocumentId { get; set; }

    /// <summary>
    /// Состояние карточки: review или checked.
    /// </summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>
    /// Короткая формулировка для экрана.
    /// </summary>
    public string Summary { get; set; } = string.Empty;

    /// <summary>
    /// Замечания. Пустой список означает готовый комплект.
    /// </summary>
    public List<DocumentCheckFindingDto> Findings { get; set; } = [];
}

/// <summary>
/// Одно замечание проверки.
/// </summary>
public class DocumentCheckFindingDto
{
    /// <summary>
    /// Идентификатор замечания.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Вид: missing, reference или header.
    /// </summary>
    public string Kind { get; set; } = string.Empty;

    /// <summary>
    /// Текст замечания.
    /// </summary>
    public string Message { get; set; } = string.Empty;
}

/// <summary>
/// Строка раздела «Проверки».
/// </summary>
public class DocumentCheckListItemDto
{
    /// <summary>
    /// Карточка документа.
    /// </summary>
    public int DocumentId { get; set; }

    /// <summary>
    /// Имя файла.
    /// </summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>
    /// Состояние карточки.
    /// </summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>
    /// Короткая формулировка.
    /// </summary>
    public string Summary { get; set; } = string.Empty;

    /// <summary>
    /// Момент проверки в UTC.
    /// </summary>
    public DateTime CreatedAt { get; set; }
}
