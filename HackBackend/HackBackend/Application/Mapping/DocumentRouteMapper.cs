using Application.DTO;
using Domain.ModelsEntity;

namespace Application.Mapping;

/// <summary>
/// Перевод схемы маршрута между моделью и DTO. Служебные поля холста сюда не попадают.
/// </summary>
public static class DocumentRouteMapper
{
    /// <summary>
    /// Собирает модель из входных данных и обрезает пробелы.
    /// </summary>
    public static DocumentRouteGraph ToModel(DocumentRouteDto request)
    {
        if (request.Roles is null || request.Nodes is null || request.Edges is null)
            throw new ArgumentException("Укажите роли, узлы и передачи.");
        if (request.Roles.Contains(null!) || request.Nodes.Contains(null!) || request.Edges.Contains(null!))
            throw new ArgumentException("В схеме есть пустой элемент.");

        return new()
    {
        Roles = request.Roles.Select(role => new RouteRole
        {
            Id = Clean(role.Id),
            Name = Clean(role.Name),
            Kind = Clean(role.Kind),
            Note = Clean(role.Note)
        }).ToList(),
        Nodes = request.Nodes.Select(node => new RouteNode
        {
            Id = Clean(node.Id),
            Type = Clean(node.Type),
            Position = new RoutePoint
            {
                X = node.Position?.X ?? double.NaN,
                Y = node.Position?.Y ?? double.NaN
            },
            Data = new RouteNodeData
            {
                RoleId = Clean(node.Data?.RoleId),
                Name = Clean(node.Data?.Name),
                Start = node.Data?.Start ?? false,
                Kind = Clean(node.Data?.Kind),
                Note = Clean(node.Data?.Note)
            }
        }).ToList(),
        Edges = request.Edges.Select(edge => new RouteEdge
        {
            Id = Clean(edge.Id),
            Source = Clean(edge.Source),
            Target = Clean(edge.Target),
            Type = Clean(edge.Type),
            Data = new RouteEdgeData
            {
                Kind = Clean(edge.Data?.Kind),
                Condition = Clean(edge.Data?.Condition)
            }
        }).ToList()
        };
    }

    /// <summary>
    /// Собирает DTO из проверенной модели.
    /// </summary>
    public static DocumentRouteDto ToDto(DocumentRouteGraph graph) => new()
    {
        Roles = graph.Roles.Select(role => new RouteRoleDto
        {
            Id = role.Id,
            Name = role.Name,
            Kind = role.Kind,
            Note = role.Note
        }).ToList(),
        Nodes = graph.Nodes.Select(node => new RouteNodeDto
        {
            Id = node.Id,
            Type = node.Type,
            Position = new RoutePointDto { X = node.Position.X, Y = node.Position.Y },
            Data = new RouteNodeDataDto
            {
                RoleId = node.Data.RoleId,
                Name = node.Data.Name,
                Start = node.Data.Start,
                Kind = node.Data.Kind,
                Note = node.Data.Note
            }
        }).ToList(),
        Edges = graph.Edges.Select(edge => new RouteEdgeDto
        {
            Id = edge.Id,
            Source = edge.Source,
            Target = edge.Target,
            Type = edge.Type,
            Data = new RouteEdgeDataDto
            {
                Kind = edge.Data.Kind,
                Condition = edge.Data.Condition
            }
        }).ToList()
    };

    private static string Clean(string? value) => value?.Trim() ?? string.Empty;
}
