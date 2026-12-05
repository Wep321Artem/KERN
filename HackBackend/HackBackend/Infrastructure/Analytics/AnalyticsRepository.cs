using Application.DTO;
using Application.RepositoryAbstruct;
using Domain.Analytics;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Analytics;

/// <summary>
/// Сохраняет аналитику через отдельный контекст PostgreSQL.
/// </summary>
public class AnalyticsRepository(AnalyticsDbContext db) : IAnalyticsRepository
{
    /// <summary>
    /// Добавляет проект в контекст.
    /// </summary>
    public Task AddProjectAsync(DimProject project, CancellationToken cancellationToken = default)
        => db.Projects.AddAsync(project, cancellationToken).AsTask();

    /// <summary>
    /// Возвращает проект без отслеживания.
    /// </summary>
    public Task<DimProject?> GetProjectAsync(int projectId, CancellationToken cancellationToken = default)
        => db.Projects.AsNoTracking().FirstOrDefaultAsync(project => project.ProjectId == projectId, cancellationToken);

    /// <summary>
    /// Возвращает отслеживаемый проект.
    /// </summary>
    public Task<DimProject?> GetProjectTrackedAsync(int projectId, CancellationToken cancellationToken = default)
        => db.Projects.FirstOrDefaultAsync(project => project.ProjectId == projectId, cancellationToken);

    /// <summary>
    /// Возвращает проекты, сначала открытые позже.
    /// </summary>
    public async Task<IReadOnlyList<DimProject>> ListProjectsAsync(CancellationToken cancellationToken = default)
        => await db.Projects.AsNoTracking().OrderByDescending(project => project.OpenedAt).ThenByDescending(project => project.ProjectId).ToListAsync(cancellationToken);

    /// <summary>
    /// Проверяет связанные редакции и решения.
    /// </summary>
    public Task<bool> ProjectHasChildrenAsync(int projectId, CancellationToken cancellationToken = default)
        => db.Versions.AnyAsync(version => version.ProjectId == projectId, cancellationToken)
            .Or(db.Decisions.AnyAsync(decision => decision.ProjectId == projectId, cancellationToken));

    /// <summary>
    /// Помечает проект удалённым.
    /// </summary>
    public void RemoveProject(DimProject project) => db.Projects.Remove(project);

    /// <summary>
    /// Добавляет редакцию в контекст.
    /// </summary>
    public Task AddVersionAsync(DimVersion version, CancellationToken cancellationToken = default)
        => db.Versions.AddAsync(version, cancellationToken).AsTask();

    /// <summary>
    /// Возвращает редакцию без отслеживания.
    /// </summary>
    public Task<DimVersion?> GetVersionAsync(int versionId, CancellationToken cancellationToken = default)
        => db.Versions.AsNoTracking().FirstOrDefaultAsync(version => version.VersionId == versionId, cancellationToken);

    /// <summary>
    /// Возвращает отслеживаемую редакцию.
    /// </summary>
    public Task<DimVersion?> GetVersionTrackedAsync(int versionId, CancellationToken cancellationToken = default)
        => db.Versions.FirstOrDefaultAsync(version => version.VersionId == versionId, cancellationToken);

    /// <summary>
    /// Возвращает редакции по проекту и номеру.
    /// </summary>
    public async Task<IReadOnlyList<DimVersion>> ListVersionsAsync(CancellationToken cancellationToken = default)
        => await db.Versions.AsNoTracking().OrderBy(version => version.ProjectId).ThenBy(version => version.VersionNo).ToListAsync(cancellationToken);

    /// <summary>
    /// Проверяет занятость номера редакции.
    /// </summary>
    public Task<bool> VersionNumberExistsAsync(int projectId, int versionNo, int? exceptVersionId, CancellationToken cancellationToken = default)
        => db.Versions.AnyAsync(
            version => version.ProjectId == projectId
                && version.VersionNo == versionNo
                && (exceptVersionId == null || version.VersionId != exceptVersionId),
            cancellationToken);

    /// <summary>
    /// Проверяет связанные прогоны и решения.
    /// </summary>
    public async Task<bool> VersionHasChildrenAsync(int versionId, CancellationToken cancellationToken = default)
        => await db.Checks.AnyAsync(check => check.VersionId == versionId, cancellationToken)
            || await db.Decisions.AnyAsync(decision => decision.VersionId == versionId, cancellationToken);

    /// <summary>
    /// Помечает редакцию удалённой.
    /// </summary>
    public void RemoveVersion(DimVersion version) => db.Versions.Remove(version);

    /// <summary>
    /// Добавляет прогон в контекст.
    /// </summary>
    public Task AddCheckAsync(FactCheck check, CancellationToken cancellationToken = default)
        => db.Checks.AddAsync(check, cancellationToken).AsTask();

    /// <summary>
    /// Возвращает прогон без отслеживания.
    /// </summary>
    public Task<FactCheck?> GetCheckAsync(int checkId, CancellationToken cancellationToken = default)
        => db.Checks.AsNoTracking().FirstOrDefaultAsync(check => check.CheckId == checkId, cancellationToken);

    /// <summary>
    /// Возвращает отслеживаемый прогон.
    /// </summary>
    public Task<FactCheck?> GetCheckTrackedAsync(int checkId, CancellationToken cancellationToken = default)
        => db.Checks.FirstOrDefaultAsync(check => check.CheckId == checkId, cancellationToken);

    /// <summary>
    /// Возвращает прогоны, сначала поздние.
    /// </summary>
    public async Task<IReadOnlyList<FactCheck>> ListChecksAsync(CancellationToken cancellationToken = default)
        => await db.Checks.AsNoTracking().OrderByDescending(check => check.CheckedAt).ThenByDescending(check => check.CheckId).ToListAsync(cancellationToken);

    /// <summary>
    /// Проверяет замечания, паспорт и строки содержания.
    /// </summary>
    public async Task<bool> CheckHasChildrenAsync(int checkId, CancellationToken cancellationToken = default)
        => await db.Findings.AnyAsync(finding => finding.CheckId == checkId, cancellationToken)
            || await db.Extractions.AnyAsync(extraction => extraction.CheckId == checkId, cancellationToken)
            || await db.Topics.AnyAsync(topic => topic.CheckId == checkId, cancellationToken)
            || await db.OperativeItems.AnyAsync(item => item.CheckId == checkId, cancellationToken)
            || await db.Amounts.AnyAsync(amount => amount.CheckId == checkId, cancellationToken)
            || await db.FundingSources.AnyAsync(source => source.CheckId == checkId, cancellationToken)
            || await db.Addressees.AnyAsync(addressee => addressee.CheckId == checkId, cancellationToken);

    /// <summary>
    /// Помечает прогон удалённым.
    /// </summary>
    public void RemoveCheck(FactCheck check) => db.Checks.Remove(check);

    /// <summary>
    /// Добавляет замечание в контекст.
    /// </summary>
    public Task AddFindingAsync(FactFinding finding, CancellationToken cancellationToken = default)
        => db.Findings.AddAsync(finding, cancellationToken).AsTask();

    /// <summary>
    /// Возвращает замечание без отслеживания.
    /// </summary>
    public Task<FactFinding?> GetFindingAsync(int findingId, CancellationToken cancellationToken = default)
        => db.Findings.AsNoTracking().FirstOrDefaultAsync(finding => finding.FindingId == findingId, cancellationToken);

    /// <summary>
    /// Возвращает отслеживаемое замечание.
    /// </summary>
    public Task<FactFinding?> GetFindingTrackedAsync(int findingId, CancellationToken cancellationToken = default)
        => db.Findings.FirstOrDefaultAsync(finding => finding.FindingId == findingId, cancellationToken);

    /// <summary>
    /// Возвращает замечания.
    /// </summary>
    public async Task<IReadOnlyList<FactFinding>> ListFindingsAsync(CancellationToken cancellationToken = default)
        => await db.Findings.AsNoTracking().OrderBy(finding => finding.CheckId).ThenBy(finding => finding.FindingId).ToListAsync(cancellationToken);

    /// <summary>
    /// Помечает замечание удалённым.
    /// </summary>
    public void RemoveFinding(FactFinding finding) => db.Findings.Remove(finding);

    /// <summary>
    /// Добавляет паспорт в контекст.
    /// </summary>
    public Task AddExtractionAsync(FactExtraction extraction, CancellationToken cancellationToken = default)
        => db.Extractions.AddAsync(extraction, cancellationToken).AsTask();

    /// <summary>
    /// Возвращает паспорт без отслеживания.
    /// </summary>
    public Task<FactExtraction?> GetExtractionAsync(int checkId, CancellationToken cancellationToken = default)
        => db.Extractions.AsNoTracking().FirstOrDefaultAsync(extraction => extraction.CheckId == checkId, cancellationToken);

    /// <summary>
    /// Возвращает отслеживаемый паспорт.
    /// </summary>
    public Task<FactExtraction?> GetExtractionTrackedAsync(int checkId, CancellationToken cancellationToken = default)
        => db.Extractions.FirstOrDefaultAsync(extraction => extraction.CheckId == checkId, cancellationToken);

    /// <summary>
    /// Возвращает паспорта.
    /// </summary>
    public async Task<IReadOnlyList<FactExtraction>> ListExtractionsAsync(CancellationToken cancellationToken = default)
        => await db.Extractions.AsNoTracking().OrderBy(extraction => extraction.CheckId).ToListAsync(cancellationToken);

    /// <summary>
    /// Помечает паспорт удалённым.
    /// </summary>
    public void RemoveExtraction(FactExtraction extraction) => db.Extractions.Remove(extraction);

    /// <summary>
    /// Добавляет решение в контекст.
    /// </summary>
    public Task AddDecisionAsync(FactDecision decision, CancellationToken cancellationToken = default)
        => db.Decisions.AddAsync(decision, cancellationToken).AsTask();

    /// <summary>
    /// Возвращает решение без отслеживания.
    /// </summary>
    public Task<FactDecision?> GetDecisionAsync(int decisionId, CancellationToken cancellationToken = default)
        => db.Decisions.AsNoTracking().FirstOrDefaultAsync(decision => decision.DecisionId == decisionId, cancellationToken);

    /// <summary>
    /// Возвращает отслеживаемое решение.
    /// </summary>
    public Task<FactDecision?> GetDecisionTrackedAsync(int decisionId, CancellationToken cancellationToken = default)
        => db.Decisions.FirstOrDefaultAsync(decision => decision.DecisionId == decisionId, cancellationToken);

    /// <summary>
    /// Возвращает решения, сначала поздние.
    /// </summary>
    public async Task<IReadOnlyList<FactDecision>> ListDecisionsAsync(CancellationToken cancellationToken = default)
        => await db.Decisions.AsNoTracking().OrderByDescending(decision => decision.DecidedAt).ThenByDescending(decision => decision.DecisionId).ToListAsync(cancellationToken);

    /// <summary>
    /// Помечает решение удалённым.
    /// </summary>
    public void RemoveDecision(FactDecision decision) => db.Decisions.Remove(decision);

    /// <summary>
    /// Сохраняет изменения контекста.
    /// </summary>
    public Task SaveAsync(CancellationToken cancellationToken = default)
        => db.SaveChangesAsync(cancellationToken);

    /// <summary>
    /// Возвращает редакцию с тем же отпечатком.
    /// </summary>
    public Task<DimVersion?> FindVersionByHashAsync(string fileHash, CancellationToken cancellationToken = default)
        => db.Versions.AsNoTracking().FirstOrDefaultAsync(version => version.FileHash == fileHash, cancellationToken);

    /// <summary>
    /// Создаёт проект, редакцию, прогон и дочерние факты. Повтор отпечатка пропускается.
    /// </summary>
    public async Task<(int VersionId, int CheckId, bool Created)> IngestReportAsync(
        AnalyticsReport report,
        CancellationToken cancellationToken = default)
    {
        var existing = await FindVersionByHashAsync(report.Version.FileHash, cancellationToken);
        if (existing is not null)
            return (existing.VersionId, 0, false);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.Projects.Add(report.Project);
        await db.SaveChangesAsync(cancellationToken);

        report.Version.ProjectId = report.Project.ProjectId;
        report.Version.VersionNo = 1;
        db.Versions.Add(report.Version);
        await db.SaveChangesAsync(cancellationToken);

        report.Check.VersionId = report.Version.VersionId;
        db.Checks.Add(report.Check);
        await db.SaveChangesAsync(cancellationToken);

        var checkId = report.Check.CheckId;
        report.Extraction.CheckId = checkId;
        db.Extractions.Add(report.Extraction);
        foreach (var finding in report.Findings)
        {
            finding.CheckId = checkId;
            db.Findings.Add(finding);
        }
        foreach (var topic in report.Topics)
        {
            topic.CheckId = checkId;
            db.Topics.Add(topic);
        }
        foreach (var item in report.OperativeItems)
        {
            item.CheckId = checkId;
            db.OperativeItems.Add(item);
        }
        foreach (var amount in report.Amounts)
        {
            amount.CheckId = checkId;
            db.Amounts.Add(amount);
        }
        foreach (var source in report.FundingSources)
        {
            source.CheckId = checkId;
            db.FundingSources.Add(source);
        }
        foreach (var addressee in report.Addressees)
        {
            addressee.CheckId = checkId;
            db.Addressees.Add(addressee);
        }
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return (report.Version.VersionId, checkId, true);
    }

    /// <summary>
    /// Первая запись создаёт акт. Повтор обновляет месяц выхода, решения и суммы.
    /// </summary>
    public async Task<bool> UpsertMetricsAsync(AnalyticsReport report, CancellationToken cancellationToken = default)
    {
        var existing = await db.Versions.FirstOrDefaultAsync(
            version => version.FileHash == report.Version.FileHash,
            cancellationToken);
        if (existing is null)
        {
            await IngestReportAsync(report, cancellationToken);
            return true;
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        existing.CreatedAt = report.Version.CreatedAt;
        var project = await db.Projects.FirstOrDefaultAsync(item => item.ProjectId == existing.ProjectId, cancellationToken);
        if (project is not null)
            project.OpenedAt = report.Version.CreatedAt;

        var check = await db.Checks
            .Where(item => item.VersionId == existing.VersionId)
            .OrderBy(item => item.CheckId)
            .FirstOrDefaultAsync(cancellationToken);
        if (check is null)
        {
            await transaction.CommitAsync(cancellationToken);
            return false;
        }

        var operative = await db.OperativeItems.Where(item => item.CheckId == check.CheckId).ToListAsync(cancellationToken);
        var amounts = await db.Amounts.Where(item => item.CheckId == check.CheckId).ToListAsync(cancellationToken);
        var funding = await db.FundingSources.Where(item => item.CheckId == check.CheckId).ToListAsync(cancellationToken);
        db.OperativeItems.RemoveRange(operative);
        db.Amounts.RemoveRange(amounts);
        db.FundingSources.RemoveRange(funding);

        foreach (var item in report.OperativeItems)
        {
            item.CheckId = check.CheckId;
            db.OperativeItems.Add(item);
        }
        foreach (var amount in report.Amounts)
        {
            amount.CheckId = check.CheckId;
            db.Amounts.Add(amount);
        }
        foreach (var source in report.FundingSources)
        {
            source.CheckId = check.CheckId;
            db.FundingSources.Add(source);
        }

        var extraction = await db.Extractions.FirstOrDefaultAsync(item => item.CheckId == check.CheckId, cancellationToken);
        if (extraction is not null)
        {
            extraction.HasCofinancing = report.Extraction.HasCofinancing;
            extraction.HasDate = report.Extraction.HasDate;
            extraction.ActType = report.Extraction.ActType ?? extraction.ActType;
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return false;
    }

    /// <summary>
    /// Сохраняет одно действие пользователя отдельным сохранением.
    /// </summary>
    public async Task AddUserActivityAsync(FactUserActivity activity, CancellationToken cancellationToken = default)
    {
        db.UserActivities.Add(activity);
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Собирает акты: один прогон на редакцию, месяц берётся из даты редакции.
    /// </summary>
    public async Task<IReadOnlyList<AnalyticsActRowDto>> ListActReportAsync(int? year, CancellationToken cancellationToken = default)
    {
        var query =
            from version in db.Versions.AsNoTracking()
            join check in db.Checks.AsNoTracking() on version.VersionId equals check.VersionId
            join extraction in db.Extractions.AsNoTracking() on check.CheckId equals extraction.CheckId
            select new
            {
                version.VersionId,
                check.CheckId,
                version.FileName,
                version.CreatedAt,
                extraction.ActType,
                extraction.HasDate,
            };
        if (year is int selected)
            query = query.Where(row => row.CreatedAt.Year == selected);

        var rows = await query.ToListAsync(cancellationToken);
        return rows
            .GroupBy(row => row.VersionId)
            .Select(group => group.OrderBy(row => row.CheckId).First())
            .OrderBy(row => row.CreatedAt)
            .ThenBy(row => row.FileName)
            .Select(row => new AnalyticsActRowDto
            {
                FileName = row.FileName,
                CreatedAt = row.CreatedAt,
                ActType = row.ActType,
                HasDate = row.HasDate,
            })
            .ToList();
    }

    /// <summary>
    /// Собирает пункты решений вместе с именем и датой акта.
    /// </summary>
    public async Task<IReadOnlyList<AnalyticsDecisionRowDto>> ListDecisionReportAsync(int? year, CancellationToken cancellationToken = default)
    {
        var query =
            from item in db.OperativeItems.AsNoTracking()
            join check in db.Checks.AsNoTracking() on item.CheckId equals check.CheckId
            join version in db.Versions.AsNoTracking() on check.VersionId equals version.VersionId
            select new { version.FileName, version.CreatedAt, item.Kind, item.Text };
        if (year is int selected)
            query = query.Where(row => row.CreatedAt.Year == selected);

        var rows = await query.ToListAsync(cancellationToken);
        return rows
            .OrderBy(row => row.CreatedAt)
            .ThenBy(row => row.FileName)
            .Select(row => new AnalyticsDecisionRowDto
            {
                FileName = row.FileName,
                Kind = row.Kind,
                Text = row.Text,
                CreatedAt = row.CreatedAt,
            })
            .ToList();
    }

    /// <summary>
    /// Собирает суммы вместе с датой акта.
    /// </summary>
    public async Task<IReadOnlyList<AnalyticsAmountRowDto>> ListAmountReportAsync(int? year, CancellationToken cancellationToken = default)
    {
        var query =
            from amount in db.Amounts.AsNoTracking()
            join check in db.Checks.AsNoTracking() on amount.CheckId equals check.CheckId
            join version in db.Versions.AsNoTracking() on check.VersionId equals version.VersionId
            select new
            {
                FileName = amount.FileName == "" ? version.FileName : amount.FileName,
                amount.Value,
                amount.Currency,
                amount.Purpose,
                version.CreatedAt,
            };
        if (year is int selected)
            query = query.Where(row => row.CreatedAt.Year == selected);

        var rows = await query.ToListAsync(cancellationToken);
        return rows
            .OrderBy(row => row.CreatedAt)
            .ThenBy(row => row.FileName)
            .Select(row => new AnalyticsAmountRowDto
            {
                FileName = row.FileName,
                Value = row.Value,
                Currency = row.Currency,
                Purpose = row.Purpose,
                CreatedAt = row.CreatedAt,
            })
            .ToList();
    }

    /// <summary>
    /// Собирает действия пользователей без имён: имена лежат в другой базе.
    /// </summary>
    public async Task<IReadOnlyList<AnalyticsActivityRowDto>> ListActivityReportAsync(int? year, CancellationToken cancellationToken = default)
    {
        var query = db.UserActivities.AsNoTracking().Select(row => new
        {
            row.UserId,
            row.FileName,
            row.Action,
            row.OccurredAt,
        });
        if (year is int selected)
            query = query.Where(row => row.OccurredAt.Year == selected);

        var rows = await query.ToListAsync(cancellationToken);
        return rows
            .OrderByDescending(row => row.OccurredAt)
            .Select(row => new AnalyticsActivityRowDto
            {
                UserId = row.UserId,
                FileName = row.FileName,
                Action = row.Action,
                OccurredAt = row.OccurredAt,
            })
            .ToList();
    }
}

/// <summary>
/// Склеивает уже запущенные проверки существования.
/// </summary>
file static class AnalyticsTaskExtensions
{
    public static async Task<bool> Or(this Task<bool> left, Task<bool> right)
        => await left || await right;
}
