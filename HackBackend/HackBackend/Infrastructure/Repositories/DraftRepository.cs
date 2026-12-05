using Application.RepositoryAbstruct;
using Domain.ModelsEntity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

/// <summary>
/// Сохраняет один черновик на пользователя.
/// </summary>
public class DraftRepository(HackBackendDbContext db) : IDraftRepository
{
    /// <summary>
    /// Возвращает черновик без отслеживания.
    /// </summary>
    public Task<Draft?> GetByUserAsync(int userId, CancellationToken cancellationToken = default)
        => db.Drafts.AsNoTracking().FirstOrDefaultAsync(draft => draft.UserId == userId, cancellationToken);

    /// <summary>
    /// Возвращает отслеживаемый черновик.
    /// </summary>
    public Task<Draft?> GetTrackedByUserAsync(int userId, CancellationToken cancellationToken = default)
        => db.Drafts.FirstOrDefaultAsync(draft => draft.UserId == userId, cancellationToken);

    /// <summary>
    /// Добавляет черновик в контекст.
    /// </summary>
    public Task AddAsync(Draft draft, CancellationToken cancellationToken = default)
        => db.Drafts.AddAsync(draft, cancellationToken).AsTask();

    /// <summary>
    /// Помечает черновик удалённым.
    /// </summary>
    public void Remove(Draft draft) => db.Drafts.Remove(draft);

    /// <summary>
    /// Сохраняет изменения контекста.
    /// </summary>
    public Task SaveAsync(CancellationToken cancellationToken = default)
        => db.SaveChangesAsync(cancellationToken);
}
