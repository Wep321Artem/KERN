using Application.DTO;
using Application.Mapping;
using Application.QueryModels.Organization;
using Application.ServicesAbstractions;
using MediatR;

namespace Application.Handlers.Query;

/// <summary>
/// Запросы конструктора: читает модели и переводит их в DTO.
/// </summary>
public class OrganizationStructureQueryHandler(IOrganizationStructureService structure) :
    IRequestHandler<ListOrganizationsQuery, List<OrganizationDto>>,
    IRequestHandler<GetOrganizationTreeQuery, OrganizationTreeDto>
{
    /// <summary>
    /// Возвращает список структур.
    /// </summary>
    public async Task<List<OrganizationDto>> Handle(ListOrganizationsQuery request, CancellationToken cancellationToken)
    {
        var organizations = await structure.ListAsync(cancellationToken);
        return organizations.Select(OrganizationStructureMapper.ToDto).ToList();
    }

    /// <summary>
    /// Возвращает дерево одной структуры.
    /// </summary>
    public async Task<OrganizationTreeDto> Handle(GetOrganizationTreeQuery request, CancellationToken cancellationToken)
    {
        var organization = await structure.GetAsync(request.Id, cancellationToken);
        return OrganizationStructureMapper.ToTree(organization);
    }
}
