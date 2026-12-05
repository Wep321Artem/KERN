using Application.DTO;
using MediatR;

namespace Application.CommandModels.Document;

/// <summary>
/// Сохраняет одну карточку документа.
/// </summary>
public class AddDocumentMarkerCommand : IRequest<DocumentMarkerDto>
{
    /// <summary>
    /// Владелец карточки.
    /// </summary>
    public int UserId { get; set; }

    /// <summary>
    /// Данные карточки.
    /// </summary>
    public CreateDocumentMarkerDto Document { get; set; } = new();
}

/// <summary>
/// Сохраняет набор карточек документов.
/// </summary>
public class AddDocumentMarkersCommand : IRequest<List<DocumentMarkerDto>>
{
    /// <summary>
    /// Владелец карточек.
    /// </summary>
    public int UserId { get; set; }

    /// <summary>
    /// Карточки документов.
    /// </summary>
    public List<CreateDocumentMarkerDto> Documents { get; set; } = [];
}

/// <summary>
/// Сохраняет PDF и карточку документа.
/// </summary>
public class AddDocumentFileCommand : IRequest<DocumentMarkerDto>
{
    /// <summary>
    /// Владелец карточки.
    /// </summary>
    public int UserId { get; set; }

    /// <summary>
    /// Имя загруженного файла.
    /// </summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>
    /// Содержимое PDF.
    /// </summary>
    public byte[] Content { get; set; } = [];
}
