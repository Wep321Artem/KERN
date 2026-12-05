using Application.DTO;
using Domain.Analytics;

namespace Application.RepositoryAbstruct;

/// <summary>
/// Хранение справочников и фактов аналитической базы.
/// </summary>
public interface IAnalyticsRepository
{
    /// <summary>
    /// Добавляет проект.
    /// </summary>
    Task AddProjectAsync(DimProject project, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает проект.
    /// </summary>
    Task<DimProject?> GetProjectAsync(int projectId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает отслеживаемый проект.
    /// </summary>
    Task<DimProject?> GetProjectTrackedAsync(int projectId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает проекты, сначала новые.
    /// </summary>
    Task<IReadOnlyList<DimProject>> ListProjectsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Проверяет, есть ли у проекта редакции, решения или сравнения.
    /// </summary>
    Task<bool> ProjectHasChildrenAsync(int projectId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Удаляет проект из контекста.
    /// </summary>
    void RemoveProject(DimProject project);

    /// <summary>
    /// Добавляет редакцию.
    /// </summary>
    Task AddVersionAsync(DimVersion version, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает редакцию.
    /// </summary>
    Task<DimVersion?> GetVersionAsync(int versionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает отслеживаемую редакцию.
    /// </summary>
    Task<DimVersion?> GetVersionTrackedAsync(int versionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает редакции, сначала новые номера.
    /// </summary>
    Task<IReadOnlyList<DimVersion>> ListVersionsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Ищет редакцию проекта с тем же номером.
    /// </summary>
    Task<bool> VersionNumberExistsAsync(int projectId, int versionNo, int? exceptVersionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Проверяет, есть ли у редакции проверки, решения или сравнения.
    /// </summary>
    Task<bool> VersionHasChildrenAsync(int versionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Удаляет редакцию из контекста.
    /// </summary>
    void RemoveVersion(DimVersion version);

    /// <summary>
    /// Добавляет прогон.
    /// </summary>
    Task AddCheckAsync(FactCheck check, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает прогон.
    /// </summary>
    Task<FactCheck?> GetCheckAsync(int checkId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает отслеживаемый прогон.
    /// </summary>
    Task<FactCheck?> GetCheckTrackedAsync(int checkId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает прогоны, сначала новые.
    /// </summary>
    Task<IReadOnlyList<FactCheck>> ListChecksAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Проверяет, есть ли у прогона замечания или паспорт.
    /// </summary>
    Task<bool> CheckHasChildrenAsync(int checkId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Удаляет прогон из контекста.
    /// </summary>
    void RemoveCheck(FactCheck check);

    /// <summary>
    /// Добавляет замечание.
    /// </summary>
    Task AddFindingAsync(FactFinding finding, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает замечание.
    /// </summary>
    Task<FactFinding?> GetFindingAsync(int findingId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает отслеживаемое замечание.
    /// </summary>
    Task<FactFinding?> GetFindingTrackedAsync(int findingId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает замечания.
    /// </summary>
    Task<IReadOnlyList<FactFinding>> ListFindingsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Удаляет замечание из контекста.
    /// </summary>
    void RemoveFinding(FactFinding finding);

    /// <summary>
    /// Добавляет паспорт.
    /// </summary>
    Task AddExtractionAsync(FactExtraction extraction, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает паспорт прогона.
    /// </summary>
    Task<FactExtraction?> GetExtractionAsync(int checkId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает отслеживаемый паспорт.
    /// </summary>
    Task<FactExtraction?> GetExtractionTrackedAsync(int checkId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает паспорта.
    /// </summary>
    Task<IReadOnlyList<FactExtraction>> ListExtractionsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Удаляет паспорт из контекста.
    /// </summary>
    void RemoveExtraction(FactExtraction extraction);

    /// <summary>
    /// Добавляет решение.
    /// </summary>
    Task AddDecisionAsync(FactDecision decision, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает решение.
    /// </summary>
    Task<FactDecision?> GetDecisionAsync(int decisionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает отслеживаемое решение.
    /// </summary>
    Task<FactDecision?> GetDecisionTrackedAsync(int decisionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает решения, сначала новые.
    /// </summary>
    Task<IReadOnlyList<FactDecision>> ListDecisionsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Удаляет решение из контекста.
    /// </summary>
    void RemoveDecision(FactDecision decision);

    /// <summary>
    /// Сохраняет изменения контекста.
    /// </summary>
    Task SaveAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Ищет редакцию по отпечатку файла.
    /// </summary>
    Task<DimVersion?> FindVersionByHashAsync(string fileHash, CancellationToken cancellationToken = default);

    /// <summary>
    /// Пишет акт отчёта одной транзакцией. Повтор отпечатка не создаёт строк.
    /// </summary>
    Task<(int VersionId, int CheckId, bool Created)> IngestReportAsync(AnalyticsReport report, CancellationToken cancellationToken = default);

    /// <summary>
    /// Создаёт акт или обновляет дату, пункты решений и суммы уже записанного.
    /// </summary>
    Task<bool> UpsertMetricsAsync(AnalyticsReport report, CancellationToken cancellationToken = default);

    /// <summary>
    /// Добавляет действие пользователя и сразу сохраняет его.
    /// </summary>
    Task AddUserActivityAsync(FactUserActivity activity, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает акты годового отчёта. Год пустой — все годы.
    /// </summary>
    Task<IReadOnlyList<AnalyticsActRowDto>> ListActReportAsync(int? year, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает пункты решений годового отчёта.
    /// </summary>
    Task<IReadOnlyList<AnalyticsDecisionRowDto>> ListDecisionReportAsync(int? year, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает названные суммы годового отчёта.
    /// </summary>
    Task<IReadOnlyList<AnalyticsAmountRowDto>> ListAmountReportAsync(int? year, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает действия пользователей. Имя пользователя ещё не заполнено.
    /// </summary>
    Task<IReadOnlyList<AnalyticsActivityRowDto>> ListActivityReportAsync(int? year, CancellationToken cancellationToken = default);
}
