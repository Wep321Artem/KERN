using Application.DTO;
using MediatR;

namespace Application.QueryModels.Document;

/// <summary>
/// Возвращает одну карточку документа.
/// </summary>
public class GetDocumentMarkerQuery : IRequest<DocumentMarkerDto>
{
    /// <summary>
    /// Владелец карточки.
    /// </summary>
    public int UserId { get; set; }

    /// <summary>
    /// Идентификатор карточки.
    /// </summary>
    public int Id { get; set; }
}

/// <summary>
/// Возвращает карточки текущего пользователя.
/// </summary>
public class GetDocumentMarkersQuery : IRequest<List<DocumentListItemDto>>
{
    /// <summary>
    /// Владелец карточек.
    /// </summary>
    public int UserId { get; set; }
}

/// <summary>
/// Возвращает PDF карточки.
/// </summary>
public class GetDocumentFileQuery : IRequest<DocumentFileContentDto>
{
    /// <summary>
    /// Владелец карточки.
    /// </summary>
    public int UserId { get; set; }

    /// <summary>
    /// Идентификатор карточки.
    /// </summary>
    public int DocumentId { get; set; }
}

/// <summary>
/// Возвращает проверку одного документа.
/// </summary>
public class GetDocumentCheckQuery : IRequest<DocumentCheckDto>
{
    /// <summary>
    /// Владелец карточки.
    /// </summary>
    public int UserId { get; set; }

    /// <summary>
    /// Идентификатор карточки.
    /// </summary>
    public int DocumentId { get; set; }
}

/// <summary>
/// Возвращает проверки текущего пользователя.
/// </summary>
public class GetDocumentChecksQuery : IRequest<List<DocumentCheckListItemDto>>
{
    /// <summary>
    /// Владелец документов.
    /// </summary>
    public int UserId { get; set; }
}
