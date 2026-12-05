using Application.DTO;
using MediatR;

namespace Application.CommandModels.Route;

/// <summary>
/// Сохраняет единственную схему маршрута учреждения.
/// </summary>
public class SaveDocumentRouteCommand : IRequest<DocumentRouteDto>
{
    /// <summary>
    /// Пользователь, который сохраняет схему.
    /// </summary>
    public int UserId { get; set; }

    /// <summary>
    /// Схема маршрута.
    /// </summary>
    public DocumentRouteDto Route { get; set; } = new();
}
