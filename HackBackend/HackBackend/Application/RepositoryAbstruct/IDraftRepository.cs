using Domain.ModelsEntity;

namespace Application.RepositoryAbstruct;

/// <summary>
/// Хранение одного черновика на пользователя.
/// </summary>
public interface IDraftRepository
{
    /// <summary>
    /// Возвращает черновик пользователя.
    /// </summary>
    Task<Draft?> GetByUserAsync(int userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает отслеживаемый черновик пользователя.
    /// </summary>
    Task<Draft?> GetTrackedByUserAsync(int userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Добавляет черновик.
    /// </summary>
    Task AddAsync(Draft draft, CancellationToken cancellationToken = default);

    /// <summary>
    /// Удаляет черновик.
    /// </summary>
    void Remove(Draft draft);

    /// <summary>
    /// Сохраняет изменения.
    /// </summary>
    Task SaveAsync(CancellationToken cancellationToken = default);
}
