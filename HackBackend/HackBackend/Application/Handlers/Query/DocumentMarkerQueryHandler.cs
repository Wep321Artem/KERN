using Application.DTO;
using Application.Mapping;
using Application.QueryModels.Document;
using Application.ServicesAbstractions;
using MediatR;

namespace Application.Handlers.Query;

/// <summary>
/// Читает карточки, файлы и проверки и переводит модели в DTO.
/// </summary>
public class DocumentMarkerQueryHandler(IDocumentMarkerService documents) :
    IRequestHandler<GetDocumentMarkerQuery, DocumentMarkerDto>,
    IRequestHandler<GetDocumentMarkersQuery, List<DocumentListItemDto>>,
    IRequestHandler<GetDocumentFileQuery, DocumentFileContentDto>,
    IRequestHandler<GetDocumentCheckQuery, DocumentCheckDto>,
    IRequestHandler<GetDocumentChecksQuery, List<DocumentCheckListItemDto>>
{
    /// <summary>
    /// Возвращает карточку по идентификатору.
    /// </summary>
    public async Task<DocumentMarkerDto> Handle(GetDocumentMarkerQuery request, CancellationToken cancellationToken)
    {
        var marker = await documents.GetAsync(request.Id, request.UserId, cancellationToken);
        return DocumentMarkerMapper.ToDto(marker);
    }

    /// <summary>
    /// Возвращает список карточек пользователя.
    /// </summary>
    public async Task<List<DocumentListItemDto>> Handle(GetDocumentMarkersQuery request, CancellationToken cancellationToken)
    {
        var markers = await documents.ListAsync(request.UserId, cancellationToken);
        return markers.Select(DocumentMarkerMapper.ToListItem).ToList();
    }

    /// <summary>
    /// Возвращает байты PDF.
    /// </summary>
    public async Task<DocumentFileContentDto> Handle(GetDocumentFileQuery request, CancellationToken cancellationToken)
    {
        var marker = await documents.GetWithFileAsync(request.DocumentId, request.UserId, cancellationToken);
        return new DocumentFileContentDto
        {
            FileName = marker.FileName,
            Content = marker.File?.Content ?? []
        };
    }

    /// <summary>
    /// Возвращает проверку одного документа.
    /// </summary>
    public async Task<DocumentCheckDto> Handle(GetDocumentCheckQuery request, CancellationToken cancellationToken)
    {
        var check = await documents.GetCheckAsync(request.DocumentId, request.UserId, cancellationToken);
        return DocumentCheckMapper.ToDto(check);
    }

    /// <summary>
    /// Возвращает проверки пользователя.
    /// </summary>
    public async Task<List<DocumentCheckListItemDto>> Handle(GetDocumentChecksQuery request, CancellationToken cancellationToken)
    {
        var checks = await documents.ListChecksAsync(request.UserId, cancellationToken);
        return checks.Select(DocumentCheckMapper.ToListItem).ToList();
    }
}
