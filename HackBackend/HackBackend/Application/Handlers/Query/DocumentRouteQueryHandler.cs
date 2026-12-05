using Application.DTO;
using Application.Mapping;
using Application.QueryModels.Route;
using Application.ServicesAbstractions;
using MediatR;

namespace Application.Handlers.Query;

/// <summary>
/// Читает схему маршрута и переводит модель в DTO.
/// </summary>
public class DocumentRouteQueryHandler(IDocumentRouteService routes) :
    IRequestHandler<GetCurrentDocumentRouteQuery, DocumentRouteDto>
{
    /// <summary>
    /// Возвращает сохранённую схему.
    /// </summary>
    public async Task<DocumentRouteDto> Handle(GetCurrentDocumentRouteQuery request, CancellationToken cancellationToken)
    {
        var graph = await routes.GetAsync(request.UserId, cancellationToken);
        return DocumentRouteMapper.ToDto(graph);
    }
}
