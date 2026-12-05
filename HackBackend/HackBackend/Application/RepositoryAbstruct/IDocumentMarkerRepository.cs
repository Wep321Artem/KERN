using Domain.ModelsEntity;

namespace Application.RepositoryAbstruct;

/// <summary>
/// Хранение карточек документов, их PDF и проверок комплекта.
/// </summary>
public interface IDocumentMarkerRepository
{
    /// <summary>
    /// Добавляет одну карточку.
    /// </summary>
    Task AddAsync(DocumentMarker marker, CancellationToken cancellationToken = default);

    /// <summary>
    /// Добавляет набор карточек.
    /// </summary>
    Task AddRangeAsync(IReadOnlyCollection<DocumentMarker> markers, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает карточку владельца.
    /// </summary>
    Task<DocumentMarker?> GetAsync(int id, int userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает карточки владельца, сначала новые.
    /// </summary>
    Task<IReadOnlyList<DocumentMarker>> ListAsync(int userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает PDF карточки владельца.
    /// </summary>
    Task<DocumentFile?> GetFileAsync(int documentId, int userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает проверку карточки владельца вместе с замечаниями и карточкой.
    /// </summary>
    Task<DocumentCheck?> GetCheckAsync(int documentId, int userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает проверки владельца, сначала новые.
    /// </summary>
    Task<IReadOnlyList<DocumentCheck>> ListChecksAsync(int userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает отслеживаемые карточки владельца, у которых есть PDF.
    /// </summary>
    Task<IReadOnlyList<DocumentMarker>> ListTrackedWithFilesAsync(int userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает имена файлов, которые уже лежат в таблице DocumentMarkers.
    /// </summary>
    Task<List<string>> GetFileNamesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Сохраняет изменения.
    /// </summary>
    Task SaveAsync(CancellationToken cancellationToken = default);
}
