using Application.CommandModels.Route;
using Application.DTO;
using Application.Mapping;
using Application.ServicesAbstractions;
using MediatR;

namespace Application.Handlers.Command;

/// <summary>
/// Принимает схему маршрута, переводит её в модель и вызывает сервис.
/// </summary>
public class DocumentRouteCommandHandler(IDocumentRouteService routes) :
    IRequestHandler<SaveDocumentRouteCommand, DocumentRouteDto>
{
    /// <summary>
    /// Сохраняет схему и возвращает DTO без служебных полей холста.
    /// </summary>
    public async Task<DocumentRouteDto> Handle(SaveDocumentRouteCommand request, CancellationToken cancellationToken)
    {
        var graph = DocumentRouteMapper.ToModel(request.Route);
        var saved = await routes.SaveAsync(request.UserId, graph, cancellationToken);
        return DocumentRouteMapper.ToDto(saved);
    }
}
