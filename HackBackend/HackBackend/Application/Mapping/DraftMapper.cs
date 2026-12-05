using Application.DTO;
using Domain.ModelsEntity;

namespace Application.Mapping;

/// <summary>
/// Перевод черновика между моделью и DTO.
/// </summary>
public static class DraftMapper
{
    /// <summary>
    /// Собирает модель из входных данных. Пустое имя остаётся пустым, разметку не обрезает.
    /// </summary>
    public static Draft ToModel(SaveDraftDto request) => new()
    {
        FileName = request.FileName?.Trim() ?? string.Empty,
        Html = request.Html ?? string.Empty
    };

    /// <summary>
    /// Собирает DTO из сохранённой модели.
    /// </summary>
    public static DraftDto ToDto(Draft draft) => new()
    {
        FileName = draft.FileName,
        Html = draft.Html,
        UpdatedAt = draft.UpdatedAt
    };
}
