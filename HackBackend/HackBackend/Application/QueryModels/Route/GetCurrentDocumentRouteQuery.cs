using Application.DTO;
using MediatR;

namespace Application.QueryModels.Route;

/// <summary>
/// Возвращает сохранённую схему маршрута.
/// </summary>
public class GetCurrentDocumentRouteQuery : IRequest<DocumentRouteDto>
{
    /// <summary>
    /// Пользователь, который запрашивает схему.
    /// </summary>
    public int UserId { get; set; }
}
