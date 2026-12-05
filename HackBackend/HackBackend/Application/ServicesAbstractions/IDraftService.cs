using Domain.ModelsEntity;

namespace Application.ServicesAbstractions;

/// <summary>
/// Один черновик на пользователя.
/// </summary>
public interface IDraftService
{
    /// <summary>
    /// Возвращает текущий черновик.
    /// </summary>
    Task<Draft> GetAsync(int userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Создаёт или заменяет черновик.
    /// </summary>
    Task<Draft> SaveAsync(Draft draft, CancellationToken cancellationToken = default);

    /// <summary>
    /// Удаляет черновик, если он есть.
    /// </summary>
    Task DeleteAsync(int userId, CancellationToken cancellationToken = default);
}
