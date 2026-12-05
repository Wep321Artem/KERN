using Application.DTO;
using Domain.Analytics;

namespace Application.ServicesAbstractions;

/// <summary>
/// Запись и чтение аналитических справочников и фактов.
/// </summary>
public interface IAnalyticsService
{
    /// <summary>
    /// Сохраняет проект.
    /// </summary>
    Task<DimProject> AddProjectAsync(DimProject project, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает проект.
    /// </summary>
    Task<DimProject> GetProjectAsync(int projectId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает проекты.
    /// </summary>
    Task<IReadOnlyList<DimProject>> ListProjectsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Обновляет проект.
    /// </summary>
    Task<DimProject> UpdateProjectAsync(DimProject project, CancellationToken cancellationToken = default);

    /// <summary>
    /// Удаляет проект без связанных строк.
    /// </summary>
    Task DeleteProjectAsync(int projectId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Сохраняет редакцию.
    /// </summary>
    Task<DimVersion> AddVersionAsync(DimVersion version, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает редакцию.
    /// </summary>
    Task<DimVersion> GetVersionAsync(int versionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает редакции.
    /// </summary>
    Task<IReadOnlyList<DimVersion>> ListVersionsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Обновляет редакцию.
    /// </summary>
    Task<DimVersion> UpdateVersionAsync(DimVersion version, CancellationToken cancellationToken = default);

    /// <summary>
    /// Удаляет редакцию без связанных строк.
    /// </summary>
    Task DeleteVersionAsync(int versionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Сохраняет прогон проверки.
    /// </summary>
    Task<FactCheck> AddCheckAsync(FactCheck check, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает прогон.
    /// </summary>
    Task<FactCheck> GetCheckAsync(int checkId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает прогоны.
    /// </summary>
    Task<IReadOnlyList<FactCheck>> ListChecksAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Обновляет прогон.
    /// </summary>
    Task<FactCheck> UpdateCheckAsync(FactCheck check, CancellationToken cancellationToken = default);

    /// <summary>
    /// Удаляет прогон без замечаний и паспорта.
    /// </summary>
    Task DeleteCheckAsync(int checkId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Сохраняет замечание.
    /// </summary>
    Task<FactFinding> AddFindingAsync(FactFinding finding, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает замечание.
    /// </summary>
    Task<FactFinding> GetFindingAsync(int findingId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает замечания.
    /// </summary>
    Task<IReadOnlyList<FactFinding>> ListFindingsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Обновляет замечание.
    /// </summary>
    Task<FactFinding> UpdateFindingAsync(FactFinding finding, CancellationToken cancellationToken = default);

    /// <summary>
    /// Удаляет замечание.
    /// </summary>
    Task DeleteFindingAsync(int findingId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Сохраняет паспорт прогона.
    /// </summary>
    Task<FactExtraction> AddExtractionAsync(FactExtraction extraction, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает паспорт.
    /// </summary>
    Task<FactExtraction> GetExtractionAsync(int checkId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает паспорта.
    /// </summary>
    Task<IReadOnlyList<FactExtraction>> ListExtractionsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Обновляет паспорт.
    /// </summary>
    Task<FactExtraction> UpdateExtractionAsync(FactExtraction extraction, CancellationToken cancellationToken = default);

    /// <summary>
    /// Удаляет паспорт.
    /// </summary>
    Task DeleteExtractionAsync(int checkId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Сохраняет решение.
    /// </summary>
    Task<FactDecision> AddDecisionAsync(FactDecision decision, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает решение.
    /// </summary>
    Task<FactDecision> GetDecisionAsync(int decisionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает решения.
    /// </summary>
    Task<IReadOnlyList<FactDecision>> ListDecisionsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Обновляет решение.
    /// </summary>
    Task<FactDecision> UpdateDecisionAsync(FactDecision decision, CancellationToken cancellationToken = default);

    /// <summary>
    /// Удаляет решение.
    /// </summary>
    Task DeleteDecisionAsync(int decisionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Записывает разобранный акт в витрину.
    /// </summary>
    Task<AnalyticsIngestResultDto> IngestAsync(AnalyticsIngestDto report, CancellationToken cancellationToken = default);

    /// <summary>
    /// Записывает метрики графиков по пакету актов.
    /// </summary>
    Task<AnalyticsMetricsResultDto> SaveMetricsAsync(IReadOnlyList<AnalyticsIngestDto> items, CancellationToken cancellationToken = default);
}
