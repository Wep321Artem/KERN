using Application.DTO;
using MediatR;

namespace Application.QueryModels.Draft;

/// <summary>
/// Возвращает текущий черновик пользователя.
/// </summary>
public class GetCurrentDraftQuery : IRequest<DraftDto>
{
    /// <summary>
    /// Владелец черновика.
    /// </summary>
    public int UserId { get; set; }
}
