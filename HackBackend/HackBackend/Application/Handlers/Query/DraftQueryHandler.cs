using Application.DTO;
using Application.Mapping;
using Application.QueryModels.Draft;
using Application.ServicesAbstractions;
using MediatR;

namespace Application.Handlers.Query;

/// <summary>
/// Читает черновик и переводит модель в DTO.
/// </summary>
public class DraftQueryHandler(IDraftService drafts) : IRequestHandler<GetCurrentDraftQuery, DraftDto>
{
    /// <summary>
    /// Возвращает текущий черновик.
    /// </summary>
    public async Task<DraftDto> Handle(GetCurrentDraftQuery request, CancellationToken cancellationToken)
    {
        var draft = await drafts.GetAsync(request.UserId, cancellationToken);
        return DraftMapper.ToDto(draft);
    }
}
