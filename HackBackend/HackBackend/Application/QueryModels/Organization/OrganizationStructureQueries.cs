using Application.DTO;
using MediatR;

namespace Application.QueryModels.Organization;

/// <summary>
/// Возвращает список организационных структур.
/// </summary>
public class ListOrganizationsQuery : IRequest<List<OrganizationDto>>;

/// <summary>
/// Возвращает дерево одной организационной структуры.
/// </summary>
public class GetOrganizationTreeQuery : IRequest<OrganizationTreeDto>
{
    /// <summary>
    /// Идентификатор структуры.
    /// </summary>
    public int Id { get; set; }
}
