using Domain.ModelsEntity;

namespace Application.RepositoryAbstruct;

/// <summary>
/// Хранение единственной схемы маршрута учреждения.
/// </summary>
public interface IDocumentRouteRepository
{
    /// <summary>
    /// Возвращает сохранённый граф или пустое значение, если схему ещё не записывали.
    /// </summary>
    Task<DocumentRouteGraph?> GetAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Записывает граф поверх прежней схемы.
    /// </summary>
    Task SaveAsync(DocumentRouteGraph graph, CancellationToken cancellationToken = default);
}
