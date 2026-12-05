using Domain.ModelsEntity;

namespace Application.ServicesAbstractions;

/// <summary>
/// Единственная схема маршрута учреждения.
/// </summary>
public interface IDocumentRouteService
{
    /// <summary>
    /// Возвращает сохранённую схему. Нужно право администратора.
    /// </summary>
    Task<DocumentRouteGraph> GetAsync(int userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Проверяет и сохраняет схему. Нужно право администратора.
    /// </summary>
    Task<DocumentRouteGraph> SaveAsync(int userId, DocumentRouteGraph graph, CancellationToken cancellationToken = default);
}
