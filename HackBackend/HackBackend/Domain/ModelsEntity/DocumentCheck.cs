namespace Domain.ModelsEntity;

/// <summary>
/// Результат проверки комплекта по одному файлу.
/// </summary>
public class DocumentCheck
{
    /// <summary>
    /// Идентификатор проверки.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Карточка, которую проверяли.
    /// </summary>
    public int DocumentId { get; set; }

    /// <summary>
    /// Карточка документа.
    /// </summary>
    public DocumentMarker Document { get; set; } = null!;

    /// <summary>
    /// Короткая формулировка для списка проверок.
    /// </summary>
    public string Summary { get; set; } = string.Empty;

    /// <summary>
    /// Момент проверки в UTC.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Замечания. Пустой список означает, что комплект готов.
    /// </summary>
    public ICollection<DocumentCheckFinding> Findings { get; set; } = [];
}
