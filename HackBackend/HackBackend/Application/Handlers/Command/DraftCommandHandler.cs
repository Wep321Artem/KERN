using Application.CommandModels.Draft;
using Application.DTO;
using Application.Mapping;
using Application.ServicesAbstractions;
using MediatR;

namespace Application.Handlers.Command;

/// <summary>
/// Принимает команды черновика, переводит их в модель и вызывает сервис.
/// </summary>
public class DraftCommandHandler(IDraftService drafts) :
    IRequestHandler<SaveDraftCommand, DraftDto>,
    IRequestHandler<DeleteDraftCommand>
{
    /// <summary>
    /// Сохраняет черновик и возвращает DTO.
    /// </summary>
    public async Task<DraftDto> Handle(SaveDraftCommand request, CancellationToken cancellationToken)
    {
        var draft = DraftMapper.ToModel(request.Draft);
        draft.UserId = request.UserId;
        var saved = await drafts.SaveAsync(draft, cancellationToken);
        return DraftMapper.ToDto(saved);
    }

    /// <summary>
    /// Удаляет черновик.
    /// </summary>
    public async Task Handle(DeleteDraftCommand request, CancellationToken cancellationToken)
        => await drafts.DeleteAsync(request.UserId, cancellationToken);
}
