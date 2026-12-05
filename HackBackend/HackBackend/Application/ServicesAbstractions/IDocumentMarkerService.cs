using Domain.ModelsEntity;

namespace Application.ServicesAbstractions;

/// <summary>
/// Проверка и сохранение карточек документов, файлов и проверок комплекта.
/// </summary>
public interface IDocumentMarkerService
{
    /// <summary>
    /// Сохраняет одну карточку и возвращает её с идентификатором.
    /// </summary>
    Task<DocumentMarker> AddAsync(DocumentMarker marker, CancellationToken cancellationToken = default);

    /// <summary>
    /// Сохраняет набор карточек одним сохранением.
    /// </summary>
    Task<IReadOnlyList<DocumentMarker>> AddRangeAsync(IReadOnlyList<DocumentMarker> markers, CancellationToken cancellationToken = default);

    /// <summary>
    /// Сохраняет PDF, считает страницы и сразу проверяет комплект.
    /// </summary>
    Task<DocumentMarker> AddFileAsync(int userId, string fileName, byte[] content, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает карточку владельца.
    /// </summary>
    Task<DocumentMarker> GetAsync(int id, int userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает карточки владельца.
    /// </summary>
    Task<IReadOnlyList<DocumentMarker>> ListAsync(int userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает карточку владельца вместе с PDF.
    /// </summary>
    Task<DocumentMarker> GetWithFileAsync(int documentId, int userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает проверку документа владельца.
    /// </summary>
    Task<DocumentCheck> GetCheckAsync(int documentId, int userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает проверки владельца.
    /// </summary>
    Task<IReadOnlyList<DocumentCheck>> ListChecksAsync(int userId, CancellationToken cancellationToken = default);
}
