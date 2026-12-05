using Application.CommandModels.Document;
using Application.DTO;
using Application.Mapping;
using Application.ServicesAbstractions;
using Domain.ModelsEntity;
using MediatR;

namespace Application.Handlers.Command;

/// <summary>
/// Принимает команды добавления карточек, переводит их в модели и вызывает сервис.
/// </summary>
public class DocumentMarkerCommandHandler(IDocumentMarkerService documents) :
    IRequestHandler<AddDocumentMarkerCommand, DocumentMarkerDto>,
    IRequestHandler<AddDocumentMarkersCommand, List<DocumentMarkerDto>>,
    IRequestHandler<AddDocumentFileCommand, DocumentMarkerDto>
{
    /// <summary>
    /// Сохраняет одну карточку и возвращает DTO.
    /// </summary>
    public async Task<DocumentMarkerDto> Handle(AddDocumentMarkerCommand request, CancellationToken cancellationToken)
    {
        var marker = DocumentMarkerMapper.ToModel(request.Document);
        marker.UserId = request.UserId;
        var saved = await documents.AddAsync(marker, cancellationToken);
        return DocumentMarkerMapper.ToDto(saved);
    }

    /// <summary>
    /// Сохраняет PDF и возвращает карточку.
    /// </summary>
    public async Task<DocumentMarkerDto> Handle(AddDocumentFileCommand request, CancellationToken cancellationToken)
    {
        var saved = await documents.AddFileAsync(request.UserId, request.FileName, request.Content, cancellationToken);
        return DocumentMarkerMapper.ToDto(saved);
    }

    /// <summary>
    /// Сохраняет набор карточек и возвращает DTO.
    /// </summary>
    public async Task<List<DocumentMarkerDto>> Handle(AddDocumentMarkersCommand request, CancellationToken cancellationToken)
    {
        var markers = new List<DocumentMarker>(request.Documents.Count);
        for (var index = 0; index < request.Documents.Count; index++)
        {
            if (request.Documents[index] is null)
                throw new ArgumentException($"Документ {index + 1}: пустой элемент списка.");

            var marker = DocumentMarkerMapper.ToModel(request.Documents[index]);
            marker.UserId = request.UserId;
            markers.Add(marker);
        }

        var saved = await documents.AddRangeAsync(markers, cancellationToken);
        return saved.Select(DocumentMarkerMapper.ToDto).ToList();
    }
}
