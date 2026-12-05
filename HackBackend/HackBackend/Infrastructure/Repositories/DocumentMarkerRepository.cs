using Application.RepositoryAbstruct;
using Domain.ModelsEntity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

/// <summary>
/// Сохраняет карточки документов, PDF и проверки через EF Core.
/// </summary>
public class DocumentMarkerRepository(HackBackendDbContext db) : IDocumentMarkerRepository
{
    /// <summary>
    /// Добавляет одну карточку в контекст.
    /// </summary>
    public Task AddAsync(DocumentMarker marker, CancellationToken cancellationToken = default)
        => db.DocumentMarkers.AddAsync(marker, cancellationToken).AsTask();

    /// <summary>
    /// Добавляет набор карточек в контекст.
    /// </summary>
    public Task AddRangeAsync(IReadOnlyCollection<DocumentMarker> markers, CancellationToken cancellationToken = default)
    {
        db.DocumentMarkers.AddRange(markers);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Возвращает карточку владельца без отслеживания.
    /// </summary>
    public Task<DocumentMarker?> GetAsync(int id, int userId, CancellationToken cancellationToken = default)
        => db.DocumentMarkers.AsNoTracking()
            .FirstOrDefaultAsync(marker => marker.Id == id && marker.UserId == userId, cancellationToken);

    /// <summary>
    /// Возвращает карточки владельца, сначала новые.
    /// </summary>
    public async Task<IReadOnlyList<DocumentMarker>> ListAsync(int userId, CancellationToken cancellationToken = default)
        => await db.DocumentMarkers.AsNoTracking()
            .Where(marker => marker.UserId == userId)
            .OrderByDescending(marker => marker.CreatedAt)
            .ThenByDescending(marker => marker.Id)
            .ToListAsync(cancellationToken);

    /// <summary>
    /// Возвращает PDF вместе с карточкой владельца.
    /// </summary>
    public Task<DocumentFile?> GetFileAsync(int documentId, int userId, CancellationToken cancellationToken = default)
        => db.DocumentFiles
            .Include(file => file.Document)
            .FirstOrDefaultAsync(file => file.DocumentId == documentId && file.Document.UserId == userId, cancellationToken);

    /// <summary>
    /// Возвращает проверку владельца с замечаниями.
    /// </summary>
    public Task<DocumentCheck?> GetCheckAsync(int documentId, int userId, CancellationToken cancellationToken = default)
        => db.DocumentChecks.AsNoTracking()
            .Include(check => check.Document)
            .Include(check => check.Findings)
            .FirstOrDefaultAsync(check => check.DocumentId == documentId && check.Document.UserId == userId, cancellationToken);

    /// <summary>
    /// Возвращает проверки владельца, сначала новые.
    /// </summary>
    public async Task<IReadOnlyList<DocumentCheck>> ListChecksAsync(int userId, CancellationToken cancellationToken = default)
        => await db.DocumentChecks.AsNoTracking()
            .Include(check => check.Document)
            .Where(check => check.Document.UserId == userId)
            .OrderByDescending(check => check.CreatedAt)
            .ThenByDescending(check => check.Id)
            .ToListAsync(cancellationToken);

    /// <summary>
    /// Возвращает отслеживаемые карточки с PDF, чтобы пересчитать комплект.
    /// </summary>
    public async Task<IReadOnlyList<DocumentMarker>> ListTrackedWithFilesAsync(int userId, CancellationToken cancellationToken = default)
        => await db.DocumentMarkers
            .Include(marker => marker.File)
            .Include(marker => marker.Check!)
            .ThenInclude(check => check.Findings)
            .Where(marker => marker.UserId == userId && marker.File != null)
            .ToListAsync(cancellationToken);

    /// <summary>
    /// Возвращает имена файлов без отслеживания.
    /// </summary>
    public Task<List<string>> GetFileNamesAsync(CancellationToken cancellationToken = default)
        => db.DocumentMarkers.AsNoTracking()
            .Select(marker => marker.FileName)
            .ToListAsync(cancellationToken);

    /// <summary>
    /// Сохраняет изменения контекста.
    /// </summary>
    public Task SaveAsync(CancellationToken cancellationToken = default)
        => db.SaveChangesAsync(cancellationToken);
}
