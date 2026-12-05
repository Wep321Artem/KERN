using Application.DTO;
using MediatR;

namespace Application.CommandModels.Draft;

/// <summary>
/// Сохраняет единственный черновик пользователя.
/// </summary>
public class SaveDraftCommand : IRequest<DraftDto>
{
    /// <summary>
    /// Владелец черновика.
    /// </summary>
    public int UserId { get; set; }

    /// <summary>
    /// Имя и разметка.
    /// </summary>
    public SaveDraftDto Draft { get; set; } = new();
}

/// <summary>
/// Удаляет текущий черновик пользователя.
/// </summary>
public class DeleteDraftCommand : IRequest
{
    /// <summary>
    /// Владелец черновика.
    /// </summary>
    public int UserId { get; set; }
}
