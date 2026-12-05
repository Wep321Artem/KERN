using Application.DTO;
using Application.RepositoryAbstruct;
using Application.ServicesAbstractions;
using Domain.Analytics;

namespace Application.Services.Analytics;

/// <summary>
/// Проверяет строки аналитики и сохраняет их в отдельной базе.
/// </summary>
public class AnalyticsService(IAnalyticsRepository repository) : IAnalyticsService
{
    /// <summary>
    /// Проверяет и сохраняет проект.
    /// </summary>
    public async Task<DimProject> AddProjectAsync(DimProject project, CancellationToken cancellationToken = default)
    {
        PrepareProject(project);
        await repository.AddProjectAsync(project, cancellationToken);
        await repository.SaveAsync(cancellationToken);
        return project;
    }

    /// <summary>
    /// Возвращает проект или сообщает, что его нет.
    /// </summary>
    public async Task<DimProject> GetProjectAsync(int projectId, CancellationToken cancellationToken = default)
        => await repository.GetProjectAsync(projectId, cancellationToken)
            ?? throw new KeyNotFoundException("Проект не найден.");

    /// <summary>
    /// Возвращает проекты.
    /// </summary>
    public Task<IReadOnlyList<DimProject>> ListProjectsAsync(CancellationToken cancellationToken = default)
        => repository.ListProjectsAsync(cancellationToken);

    /// <summary>
    /// Обновляет проект.
    /// </summary>
    public async Task<DimProject> UpdateProjectAsync(DimProject project, CancellationToken cancellationToken = default)
    {
        var existing = await repository.GetProjectTrackedAsync(project.ProjectId, cancellationToken)
            ?? throw new KeyNotFoundException("Проект не найден.");
        PrepareProject(project);
        existing.OwnerUserId = project.OwnerUserId;
        existing.Title = project.Title;
        existing.OpenedAt = project.OpenedAt;
        await repository.SaveAsync(cancellationToken);
        return existing;
    }

    /// <summary>
    /// Удаляет проект, если на него никто не ссылается.
    /// </summary>
    public async Task DeleteProjectAsync(int projectId, CancellationToken cancellationToken = default)
    {
        var existing = await repository.GetProjectTrackedAsync(projectId, cancellationToken)
            ?? throw new KeyNotFoundException("Проект не найден.");
        if (await repository.ProjectHasChildrenAsync(projectId, cancellationToken))
            throw new ArgumentException("Сначала удалите редакции и решения проекта.");

        repository.RemoveProject(existing);
        await repository.SaveAsync(cancellationToken);
    }

    /// <summary>
    /// Проверяет и сохраняет редакцию.
    /// </summary>
    public async Task<DimVersion> AddVersionAsync(DimVersion version, CancellationToken cancellationToken = default)
    {
        await PrepareVersionAsync(version, null, cancellationToken);
        await repository.AddVersionAsync(version, cancellationToken);
        await repository.SaveAsync(cancellationToken);
        return version;
    }

    /// <summary>
    /// Возвращает редакцию или сообщает, что её нет.
    /// </summary>
    public async Task<DimVersion> GetVersionAsync(int versionId, CancellationToken cancellationToken = default)
        => await repository.GetVersionAsync(versionId, cancellationToken)
            ?? throw new KeyNotFoundException("Редакция не найдена.");

    /// <summary>
    /// Возвращает редакции.
    /// </summary>
    public Task<IReadOnlyList<DimVersion>> ListVersionsAsync(CancellationToken cancellationToken = default)
        => repository.ListVersionsAsync(cancellationToken);

    /// <summary>
    /// Обновляет редакцию.
    /// </summary>
    public async Task<DimVersion> UpdateVersionAsync(DimVersion version, CancellationToken cancellationToken = default)
    {
        var existing = await repository.GetVersionTrackedAsync(version.VersionId, cancellationToken)
            ?? throw new KeyNotFoundException("Редакция не найдена.");
        await PrepareVersionAsync(version, version.VersionId, cancellationToken);
        existing.ProjectId = version.ProjectId;
        existing.SourceDocumentId = version.SourceDocumentId;
        existing.VersionNo = version.VersionNo;
        existing.FileName = version.FileName;
        existing.FileHash = version.FileHash;
        existing.CreatedAt = version.CreatedAt;
        await repository.SaveAsync(cancellationToken);
        return existing;
    }

    /// <summary>
    /// Удаляет редакцию, если на неё никто не ссылается.
    /// </summary>
    public async Task DeleteVersionAsync(int versionId, CancellationToken cancellationToken = default)
    {
        var existing = await repository.GetVersionTrackedAsync(versionId, cancellationToken)
            ?? throw new KeyNotFoundException("Редакция не найдена.");
        if (await repository.VersionHasChildrenAsync(versionId, cancellationToken))
            throw new ArgumentException("Сначала удалите проверки и решения редакции.");

        repository.RemoveVersion(existing);
        await repository.SaveAsync(cancellationToken);
    }

    /// <summary>
    /// Сохраняет прогон проверки.
    /// </summary>
    public async Task<FactCheck> AddCheckAsync(FactCheck check, CancellationToken cancellationToken = default)
    {
        await PrepareCheckAsync(check, cancellationToken);
        await repository.AddCheckAsync(check, cancellationToken);
        await repository.SaveAsync(cancellationToken);
        return check;
    }

    /// <summary>
    /// Возвращает прогон или сообщает, что его нет.
    /// </summary>
    public async Task<FactCheck> GetCheckAsync(int checkId, CancellationToken cancellationToken = default)
        => await repository.GetCheckAsync(checkId, cancellationToken)
            ?? throw new KeyNotFoundException("Проверка не найдена.");

    /// <summary>
    /// Возвращает прогоны.
    /// </summary>
    public Task<IReadOnlyList<FactCheck>> ListChecksAsync(CancellationToken cancellationToken = default)
        => repository.ListChecksAsync(cancellationToken);

    /// <summary>
    /// Обновляет прогон.
    /// </summary>
    public async Task<FactCheck> UpdateCheckAsync(FactCheck check, CancellationToken cancellationToken = default)
    {
        var existing = await repository.GetCheckTrackedAsync(check.CheckId, cancellationToken)
            ?? throw new KeyNotFoundException("Проверка не найдена.");
        await PrepareCheckAsync(check, cancellationToken);
        existing.VersionId = check.VersionId;
        existing.CheckedAt = check.CheckedAt;
        existing.Checker = check.Checker;
        existing.ModelStatus = check.ModelStatus;
        existing.FindingCount = check.FindingCount;
        existing.CriticalCount = check.CriticalCount;
        existing.HasFinding = check.HasFinding;
        existing.HasCritical = check.HasCritical;
        await repository.SaveAsync(cancellationToken);
        return existing;
    }

    /// <summary>
    /// Удаляет прогон, если у него нет замечаний и паспорта.
    /// </summary>
    public async Task DeleteCheckAsync(int checkId, CancellationToken cancellationToken = default)
    {
        var existing = await repository.GetCheckTrackedAsync(checkId, cancellationToken)
            ?? throw new KeyNotFoundException("Проверка не найдена.");
        if (await repository.CheckHasChildrenAsync(checkId, cancellationToken))
            throw new ArgumentException("Сначала удалите замечания, паспорт и показатели содержания.");

        repository.RemoveCheck(existing);
        await repository.SaveAsync(cancellationToken);
    }

    /// <summary>
    /// Сохраняет замечание.
    /// </summary>
    public async Task<FactFinding> AddFindingAsync(FactFinding finding, CancellationToken cancellationToken = default)
    {
        await PrepareFindingAsync(finding, cancellationToken);
        await repository.AddFindingAsync(finding, cancellationToken);
        await repository.SaveAsync(cancellationToken);
        return finding;
    }

    /// <summary>
    /// Возвращает замечание или сообщает, что его нет.
    /// </summary>
    public async Task<FactFinding> GetFindingAsync(int findingId, CancellationToken cancellationToken = default)
        => await repository.GetFindingAsync(findingId, cancellationToken)
            ?? throw new KeyNotFoundException("Замечание не найдено.");

    /// <summary>
    /// Возвращает замечания.
    /// </summary>
    public Task<IReadOnlyList<FactFinding>> ListFindingsAsync(CancellationToken cancellationToken = default)
        => repository.ListFindingsAsync(cancellationToken);

    /// <summary>
    /// Обновляет замечание.
    /// </summary>
    public async Task<FactFinding> UpdateFindingAsync(FactFinding finding, CancellationToken cancellationToken = default)
    {
        var existing = await repository.GetFindingTrackedAsync(finding.FindingId, cancellationToken)
            ?? throw new KeyNotFoundException("Замечание не найдено.");
        await PrepareFindingAsync(finding, cancellationToken);
        existing.CheckId = finding.CheckId;
        existing.Code = finding.Code;
        existing.Severity = finding.Severity;
        existing.Source = finding.Source;
        existing.Message = finding.Message;
        await repository.SaveAsync(cancellationToken);
        return existing;
    }

    /// <summary>
    /// Удаляет замечание.
    /// </summary>
    public async Task DeleteFindingAsync(int findingId, CancellationToken cancellationToken = default)
    {
        var existing = await repository.GetFindingTrackedAsync(findingId, cancellationToken)
            ?? throw new KeyNotFoundException("Замечание не найдено.");
        repository.RemoveFinding(existing);
        await repository.SaveAsync(cancellationToken);
    }

    /// <summary>
    /// Сохраняет паспорт прогона.
    /// </summary>
    public async Task<FactExtraction> AddExtractionAsync(FactExtraction extraction, CancellationToken cancellationToken = default)
    {
        await PrepareExtractionAsync(extraction, cancellationToken);
        if (await repository.GetExtractionAsync(extraction.CheckId, cancellationToken) is not null)
            throw new ArgumentException("Паспорт этой проверки уже есть.");

        await repository.AddExtractionAsync(extraction, cancellationToken);
        await repository.SaveAsync(cancellationToken);
        return extraction;
    }

    /// <summary>
    /// Возвращает паспорт или сообщает, что его нет.
    /// </summary>
    public async Task<FactExtraction> GetExtractionAsync(int checkId, CancellationToken cancellationToken = default)
        => await repository.GetExtractionAsync(checkId, cancellationToken)
            ?? throw new KeyNotFoundException("Паспорт проверки не найден.");

    /// <summary>
    /// Возвращает паспорта.
    /// </summary>
    public Task<IReadOnlyList<FactExtraction>> ListExtractionsAsync(CancellationToken cancellationToken = default)
        => repository.ListExtractionsAsync(cancellationToken);

    /// <summary>
    /// Обновляет паспорт.
    /// </summary>
    public async Task<FactExtraction> UpdateExtractionAsync(FactExtraction extraction, CancellationToken cancellationToken = default)
    {
        var existing = await repository.GetExtractionTrackedAsync(extraction.CheckId, cancellationToken)
            ?? throw new KeyNotFoundException("Паспорт проверки не найден.");
        await PrepareExtractionAsync(extraction, cancellationToken);
        CopyExtraction(extraction, existing);
        await repository.SaveAsync(cancellationToken);
        return existing;
    }

    /// <summary>
    /// Удаляет паспорт.
    /// </summary>
    public async Task DeleteExtractionAsync(int checkId, CancellationToken cancellationToken = default)
    {
        var existing = await repository.GetExtractionTrackedAsync(checkId, cancellationToken)
            ?? throw new KeyNotFoundException("Паспорт проверки не найден.");
        repository.RemoveExtraction(existing);
        await repository.SaveAsync(cancellationToken);
    }

    /// <summary>
    /// Сохраняет решение согласующего.
    /// </summary>
    public async Task<FactDecision> AddDecisionAsync(FactDecision decision, CancellationToken cancellationToken = default)
    {
        await PrepareDecisionAsync(decision, cancellationToken);
        await repository.AddDecisionAsync(decision, cancellationToken);
        await repository.SaveAsync(cancellationToken);
        return decision;
    }

    /// <summary>
    /// Возвращает решение или сообщает, что его нет.
    /// </summary>
    public async Task<FactDecision> GetDecisionAsync(int decisionId, CancellationToken cancellationToken = default)
        => await repository.GetDecisionAsync(decisionId, cancellationToken)
            ?? throw new KeyNotFoundException("Решение не найдено.");

    /// <summary>
    /// Возвращает решения.
    /// </summary>
    public Task<IReadOnlyList<FactDecision>> ListDecisionsAsync(CancellationToken cancellationToken = default)
        => repository.ListDecisionsAsync(cancellationToken);

    /// <summary>
    /// Обновляет решение.
    /// </summary>
    public async Task<FactDecision> UpdateDecisionAsync(FactDecision decision, CancellationToken cancellationToken = default)
    {
        var existing = await repository.GetDecisionTrackedAsync(decision.DecisionId, cancellationToken)
            ?? throw new KeyNotFoundException("Решение не найдено.");
        await PrepareDecisionAsync(decision, cancellationToken);
        existing.ProjectId = decision.ProjectId;
        existing.VersionId = decision.VersionId;
        existing.UserId = decision.UserId;
        existing.RouteRoleId = decision.RouteRoleId;
        existing.DecidedAt = decision.DecidedAt;
        existing.Decision = decision.Decision;
        await repository.SaveAsync(cancellationToken);
        return existing;
    }

    /// <summary>
    /// Удаляет решение.
    /// </summary>
    public async Task DeleteDecisionAsync(int decisionId, CancellationToken cancellationToken = default)
    {
        var existing = await repository.GetDecisionTrackedAsync(decisionId, cancellationToken)
            ?? throw new KeyNotFoundException("Решение не найдено.");
        repository.RemoveDecision(existing);
        await repository.SaveAsync(cancellationToken);
    }

    /// <summary>
    /// Проверяет пакет отчёта и пишет его в аналитическую базу.
    /// </summary>
    public async Task<AnalyticsIngestResultDto> IngestAsync(AnalyticsIngestDto report, CancellationToken cancellationToken = default)
    {
        var graph = BuildReport(report);
        var (versionId, checkId, created) = await repository.IngestReportAsync(graph, cancellationToken);
        return new AnalyticsIngestResultDto
        {
            VersionId = versionId,
            CheckId = checkId,
            Created = created,
        };
    }

    /// <summary>
    /// Пишет дату, решения и суммы. Повтор того же файла обновляет эти поля.
    /// </summary>
    public async Task<AnalyticsMetricsResultDto> SaveMetricsAsync(
        IReadOnlyList<AnalyticsIngestDto> items,
        CancellationToken cancellationToken = default)
    {
        var result = new AnalyticsMetricsResultDto();
        foreach (var item in (items ?? []).Take(50))
        {
            var created = await repository.UpsertMetricsAsync(BuildReport(item), cancellationToken);
            if (created)
                result.Created++;
            else
                result.Updated++;
        }
        return result;
    }

    private static AnalyticsReport BuildReport(AnalyticsIngestDto report)
    {
        if (report.OwnerUserId <= 0)
            throw new ArgumentException("Укажите владельца проекта.");
        if (report.SourceDocumentId < 0)
            throw new ArgumentException("Карточка документа не может быть отрицательной.");
        var title = Require(report.Title, 300, "Укажите название проекта.", "Название проекта длиннее 300 символов.");
        var fileName = Require(report.FileName, 500, "Укажите имя файла.", "Имя файла длиннее 500 символов.");
        var fileHash = Require(report.FileHash, 128, "Укажите отпечаток файла.", "Отпечаток файла длиннее 128 символов.");
        var createdAt = Utc(report.CreatedAt, "Укажите дату редакции.");
        var readStatus = OneOf(report.ReadStatus, AnalyticsValues.ReadStatuses, "Укажите читаемость: text или scan_unreadable.");
        var checker = OneOf(report.Checker, AnalyticsValues.Checkers, "Укажите, кто выполнял проверку: rules, model или both.");
        var modelStatus = OneOf(report.ModelStatus, AnalyticsValues.ModelStatuses, "Укажите состояние модели: ok, unavailable или not_used.");
        var repeal = OneOf(string.IsNullOrWhiteSpace(report.RepealKind) ? "none" : report.RepealKind, AnalyticsValues.RepealKinds, "Укажите отмену: none, full или partial.");
        var findings = BuildFindings(report.Findings);
        var critical = findings.Count(item => item.Severity == "critical");
        return new AnalyticsReport
        {
            Project = new DimProject
            {
                OwnerUserId = report.OwnerUserId,
                Title = title,
                OpenedAt = createdAt,
            },
            Version = new DimVersion
            {
                SourceDocumentId = report.SourceDocumentId,
                FileName = fileName,
                FileHash = fileHash,
                CreatedAt = createdAt,
            },
            Check = new FactCheck
            {
                CheckedAt = createdAt,
                Checker = checker,
                ModelStatus = modelStatus,
                FindingCount = findings.Count,
                CriticalCount = critical,
                HasFinding = findings.Count > 0,
                HasCritical = critical > 0,
            },
            Extraction = new FactExtraction
            {
                ActType = Optional(report.ActType, 200, "Тип акта длиннее 200 символов."),
                RepealKind = repeal,
                HasCofinancing = report.HasCofinancing,
                HasDate = report.HasDate,
                HasNumber = report.HasNumber,
                HasPlace = report.HasPlace,
                HasBasis = report.HasBasis,
                HasFio = report.HasFio,
                HasPosition = report.HasPosition,
                HasSignature = report.HasSignature,
                ReadStatus = readStatus,
            },
            Findings = findings,
            Topics = BuildTopics(report.Topics),
            OperativeItems = BuildOperative(report.OperativeItems),
            Amounts = BuildAmounts(report.Amounts, fileName),
            FundingSources = BuildFunding(report.FundingSources),
            Addressees = BuildAddressees(report.Addressees),
        };
    }

    private static List<FactFinding> BuildFindings(IReadOnlyList<AnalyticsIngestFindingDto>? items)
    {
        var findings = new List<FactFinding>();
        foreach (var item in (items ?? []).Take(40))
        {
            findings.Add(new FactFinding
            {
                Code = Require(item.Code, 64, "Укажите код замечания.", "Код замечания длиннее 64 символов."),
                Severity = OneOf(item.Severity, AnalyticsValues.Severities, "Укажите важность: info, warn или critical."),
                Source = OneOf(item.Source, AnalyticsValues.FindingSources, "Укажите источник: browser, rules или model."),
                Message = Require(item.Message, 500, "Укажите текст замечания.", "Текст замечания длиннее 500 символов."),
            });
        }
        return findings;
    }

    private static List<FactTopic> BuildTopics(IReadOnlyList<AnalyticsIngestTopicDto>? items)
    {
        var topics = new List<FactTopic>();
        var primaryUsed = false;
        foreach (var item in (items ?? []).Take(12))
        {
            var primary = item.IsPrimary && !primaryUsed;
            if (primary)
                primaryUsed = true;
            topics.Add(new FactTopic
            {
                Label = Require(item.Label, 200, "Укажите тему.", "Тема длиннее 200 символов."),
                IsPrimary = primary,
            });
        }
        return topics;
    }

    private static List<FactOperativeItem> BuildOperative(IReadOnlyList<AnalyticsIngestOperativeDto>? items)
    {
        var result = new List<FactOperativeItem>();
        foreach (var item in (items ?? []).Take(30))
        {
            result.Add(new FactOperativeItem
            {
                Kind = OneOf(item.Kind, AnalyticsValues.OperativeKinds, "Укажите вид пункта: provision, assignment, measure_introduced или measure_cancelled."),
                Text = Require(item.Text, 2000, "Укажите формулировку пункта.", "Формулировка пункта длиннее 2000 символов."),
            });
        }
        return result;
    }

    private static List<FactAmount> BuildAmounts(IReadOnlyList<AnalyticsIngestAmountDto>? items, string fileName)
    {
        var result = new List<FactAmount>();
        foreach (var item in (items ?? []).Take(20))
        {
            if (item.Value < 0)
                throw new ArgumentException("Сумма не может быть отрицательной.");
            result.Add(new FactAmount
            {
                FileName = fileName,
                Value = item.Value,
                Currency = Require(item.Currency, 16, "Укажите валюту.", "Валюта длиннее 16 символов."),
                Purpose = Require(item.Purpose, 500, "Укажите назначение суммы.", "Назначение суммы длиннее 500 символов."),
            });
        }
        return result;
    }

    private static List<FactFundingSource> BuildFunding(IReadOnlyList<AnalyticsIngestFundingDto>? items)
    {
        var result = new List<FactFundingSource>();
        foreach (var item in (items ?? []).Take(8))
        {
            result.Add(new FactFundingSource
            {
                Source = Require(item.Source, 300, "Укажите источник финансирования.", "Источник финансирования длиннее 300 символов."),
                Share = item.Share,
            });
        }
        return result;
    }

    private static List<FactAddressee> BuildAddressees(IReadOnlyList<AnalyticsIngestAddresseeDto>? items)
    {
        var result = new List<FactAddressee>();
        foreach (var item in (items ?? []).Take(20))
        {
            result.Add(new FactAddressee
            {
                Name = Require(item.Name, 300, "Укажите адресата.", "Адресат длиннее 300 символов."),
                Audience = OneOf(item.Audience, AnalyticsValues.Audiences, "Укажите группу адресата: ministry, municipality или organization."),
                IsGroup = item.IsGroup,
            });
        }
        return result;
    }

    private static void PrepareProject(DimProject project)
    {
        if (project.OwnerUserId <= 0)
            throw new ArgumentException("Укажите владельца проекта.");
        project.Title = Require(project.Title, 300, "Укажите название проекта.", "Название проекта длиннее 300 символов.");
        project.OpenedAt = Utc(project.OpenedAt, "Укажите дату открытия проекта.");
    }

    private async Task PrepareVersionAsync(DimVersion version, int? exceptVersionId, CancellationToken cancellationToken)
    {
        if (await repository.GetProjectAsync(version.ProjectId, cancellationToken) is null)
            throw new ArgumentException("Проект не найден.");
        if (version.SourceDocumentId <= 0)
            throw new ArgumentException("Укажите карточку документа.");
        if (version.VersionNo <= 0)
            throw new ArgumentException("Номер редакции начинается с 1.");
        version.FileName = Require(version.FileName, 500, "Укажите имя файла.", "Имя файла длиннее 500 символов.");
        version.FileHash = Require(version.FileHash, 128, "Укажите отпечаток файла.", "Отпечаток файла длиннее 128 символов.");
        version.CreatedAt = Utc(version.CreatedAt, "Укажите дату редакции.");
        if (await repository.VersionNumberExistsAsync(version.ProjectId, version.VersionNo, exceptVersionId, cancellationToken))
            throw new ArgumentException("Редакция с таким номером уже есть.");
    }

    private async Task PrepareCheckAsync(FactCheck check, CancellationToken cancellationToken)
    {
        if (await repository.GetVersionAsync(check.VersionId, cancellationToken) is null)
            throw new ArgumentException("Редакция не найдена.");
        check.CheckedAt = Utc(check.CheckedAt, "Укажите время проверки.");
        check.Checker = OneOf(check.Checker, AnalyticsValues.Checkers, "Укажите, кто выполнял проверку: rules, model или both.");
        check.ModelStatus = OneOf(check.ModelStatus, AnalyticsValues.ModelStatuses, "Укажите состояние модели: ok, unavailable или not_used.");
        if (check.FindingCount < 0 || check.CriticalCount < 0)
            throw new ArgumentException("Число замечаний не может быть отрицательным.");
        if (check.CriticalCount > check.FindingCount)
            throw new ArgumentException("Критических замечаний больше, чем всех замечаний.");
    }

    private async Task PrepareFindingAsync(FactFinding finding, CancellationToken cancellationToken)
    {
        if (await repository.GetCheckAsync(finding.CheckId, cancellationToken) is null)
            throw new ArgumentException("Проверка не найдена.");
        finding.Code = Require(finding.Code, 64, "Укажите код замечания.", "Код замечания длиннее 64 символов.");
        finding.Severity = OneOf(finding.Severity, AnalyticsValues.Severities, "Укажите важность: info, warn или critical.");
        finding.Source = OneOf(finding.Source, AnalyticsValues.FindingSources, "Укажите источник: browser, rules или model.");
        finding.Message = Require(finding.Message, 500, "Укажите текст замечания.", "Текст замечания длиннее 500 символов.");
    }

    private async Task PrepareExtractionAsync(FactExtraction extraction, CancellationToken cancellationToken)
    {
        if (extraction.CheckId <= 0 || await repository.GetCheckAsync(extraction.CheckId, cancellationToken) is null)
            throw new ArgumentException("Проверка не найдена.");
        extraction.ActType = Optional(extraction.ActType, 200, "Тип акта длиннее 200 символов.");
        extraction.EffectiveText = Optional(extraction.EffectiveText, 2000, "Формула вступления в силу длиннее 2000 символов.");
        extraction.SignerName = Optional(extraction.SignerName, 300, "ФИО подписанта длиннее 300 символов.");
        extraction.SignerPosition = Optional(extraction.SignerPosition, 300, "Должность подписанта длиннее 300 символов.");
        extraction.SignatureStatus = OptionalOneOf(extraction.SignatureStatus, AnalyticsValues.SignatureStatuses, "Укажите подпись: confirmed, electronic или unknown.");
        extraction.RepealKind = OneOf(string.IsNullOrWhiteSpace(extraction.RepealKind) ? "none" : extraction.RepealKind, AnalyticsValues.RepealKinds, "Укажите отмену: none, full или partial.");
        extraction.ReadStatus = OneOf(extraction.ReadStatus, AnalyticsValues.ReadStatuses, "Укажите читаемость: text или scan_unreadable.");
    }

    private async Task PrepareDecisionAsync(FactDecision decision, CancellationToken cancellationToken)
    {
        if (await repository.GetProjectAsync(decision.ProjectId, cancellationToken) is null)
            throw new ArgumentException("Проект не найден.");
        var version = await repository.GetVersionAsync(decision.VersionId, cancellationToken)
            ?? throw new ArgumentException("Редакция не найдена.");
        if (version.ProjectId != decision.ProjectId)
            throw new ArgumentException("Редакция относится к другому проекту.");
        if (decision.UserId <= 0)
            throw new ArgumentException("Укажите пользователя, который принял решение.");
        decision.RouteRoleId = Optional(decision.RouteRoleId, 100, "Идентификатор роли длиннее 100 символов.");
        decision.DecidedAt = Utc(decision.DecidedAt, "Укажите время решения.");
        decision.Decision = OneOf(decision.Decision, AnalyticsValues.Decisions, "Укажите решение: pass, reject или return.");
    }

    private static void CopyExtraction(FactExtraction source, FactExtraction target)
    {
        target.ActType = source.ActType;
        target.EffectiveText = source.EffectiveText;
        target.EffectiveOn = source.EffectiveOn;
        target.HasFio = source.HasFio;
        target.HasPosition = source.HasPosition;
        target.HasSignature = source.HasSignature;
        target.SignerName = source.SignerName;
        target.SignerPosition = source.SignerPosition;
        target.SignatureStatus = source.SignatureStatus;
        target.RepealKind = source.RepealKind;
        target.HasCofinancing = source.HasCofinancing;
        target.HasDate = source.HasDate;
        target.HasNumber = source.HasNumber;
        target.HasPlace = source.HasPlace;
        target.HasBasis = source.HasBasis;
        target.ReadStatus = source.ReadStatus;
    }

    private static DateTime Utc(DateTime value, string missingMessage)
    {
        if (value == default)
            throw new ArgumentException(missingMessage);
        return value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
    }

    private static string Require(string? value, int maxLength, string missingMessage, string tooLongMessage)
    {
        var text = value?.Trim() ?? string.Empty;
        if (text.Length == 0)
            throw new ArgumentException(missingMessage);
        if (text.Length > maxLength)
            throw new ArgumentException(tooLongMessage);
        return text;
    }

    private static string? Optional(string? value, int maxLength, string tooLongMessage)
    {
        var text = value?.Trim() ?? string.Empty;
        if (text.Length == 0)
            return null;
        if (text.Length > maxLength)
            throw new ArgumentException(tooLongMessage);
        return text;
    }

    private static string OneOf(string? value, string[] allowed, string message)
    {
        var text = value?.Trim() ?? string.Empty;
        if (!allowed.Contains(text))
            throw new ArgumentException(message);
        return text;
    }

    private static string? OptionalOneOf(string? value, string[] allowed, string message)
    {
        var text = value?.Trim() ?? string.Empty;
        if (text.Length == 0)
            return null;
        if (!allowed.Contains(text))
            throw new ArgumentException(message);
        return text;
    }
}
