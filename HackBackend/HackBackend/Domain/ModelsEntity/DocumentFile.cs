namespace Domain.ModelsEntity;

/// <summary>
/// Байты PDF, приложенные к карточке.
/// </summary>
public class DocumentFile
{
    /// <summary>
    /// Идентификатор карточки. Он же первичный ключ файла.
    /// </summary>
    public int DocumentId { get; set; }

    /// <summary>
    /// Карточка документа.
    /// </summary>
    public DocumentMarker Document { get; set; } = null!;

    /// <summary>
    /// Содержимое PDF.
    /// </summary>
    public byte[] Content { get; set; } = [];
}
