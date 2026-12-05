using Application.DTO;
using Domain.Analytics;

namespace Application.Mapping;

/// <summary>
/// Перевод строк аналитики между моделью и DTO.
/// </summary>
public static class AnalyticsMapper
{
    /// <summary>
    /// Собирает проект из DTO.
    /// </summary>
    public static DimProject ToProject(AnalyticsProjectDto dto) => new()
    {
        ProjectId = dto.ProjectId,
        OwnerUserId = dto.OwnerUserId,
        Title = dto.Title,
        OpenedAt = dto.OpenedAt
    };

    /// <summary>
    /// Собирает DTO проекта.
    /// </summary>
    public static AnalyticsProjectDto ToProjectDto(DimProject project) => new()
    {
        ProjectId = project.ProjectId,
        OwnerUserId = project.OwnerUserId,
        Title = project.Title,
        OpenedAt = project.OpenedAt
    };

    /// <summary>
    /// Собирает редакцию из DTO.
    /// </summary>
    public static DimVersion ToVersion(AnalyticsVersionDto dto) => new()
    {
        VersionId = dto.VersionId,
        ProjectId = dto.ProjectId,
        SourceDocumentId = dto.SourceDocumentId,
        VersionNo = dto.VersionNo,
        FileName = dto.FileName,
        FileHash = dto.FileHash,
        CreatedAt = dto.CreatedAt
    };

    /// <summary>
    /// Собирает DTO редакции.
    /// </summary>
    public static AnalyticsVersionDto ToVersionDto(DimVersion version) => new()
    {
        VersionId = version.VersionId,
        ProjectId = version.ProjectId,
        SourceDocumentId = version.SourceDocumentId,
        VersionNo = version.VersionNo,
        FileName = version.FileName,
        FileHash = version.FileHash,
        CreatedAt = version.CreatedAt
    };

    /// <summary>
    /// Собирает прогон из DTO.
    /// </summary>
    public static FactCheck ToCheck(AnalyticsCheckDto dto) => new()
    {
        CheckId = dto.CheckId,
        VersionId = dto.VersionId,
        CheckedAt = dto.CheckedAt,
        Checker = dto.Checker,
        ModelStatus = dto.ModelStatus,
        FindingCount = dto.FindingCount,
        CriticalCount = dto.CriticalCount,
        HasFinding = dto.HasFinding,
        HasCritical = dto.HasCritical
    };

    /// <summary>
    /// Собирает DTO прогона.
    /// </summary>
    public static AnalyticsCheckDto ToCheckDto(FactCheck check) => new()
    {
        CheckId = check.CheckId,
        VersionId = check.VersionId,
        CheckedAt = check.CheckedAt,
        Checker = check.Checker,
        ModelStatus = check.ModelStatus,
        FindingCount = check.FindingCount,
        CriticalCount = check.CriticalCount,
        HasFinding = check.HasFinding,
        HasCritical = check.HasCritical
    };

    /// <summary>
    /// Собирает замечание из DTO.
    /// </summary>
    public static FactFinding ToFinding(AnalyticsFindingDto dto) => new()
    {
        FindingId = dto.FindingId,
        CheckId = dto.CheckId,
        Code = dto.Code,
        Severity = dto.Severity,
        Source = dto.Source,
        Message = dto.Message
    };

    /// <summary>
    /// Собирает DTO замечания.
    /// </summary>
    public static AnalyticsFindingDto ToFindingDto(FactFinding finding) => new()
    {
        FindingId = finding.FindingId,
        CheckId = finding.CheckId,
        Code = finding.Code,
        Severity = finding.Severity,
        Source = finding.Source,
        Message = finding.Message
    };

    /// <summary>
    /// Собирает паспорт из DTO.
    /// </summary>
    public static FactExtraction ToExtraction(AnalyticsExtractionDto dto) => new()
    {
        CheckId = dto.CheckId,
        ActType = dto.ActType,
        EffectiveText = dto.EffectiveText,
        EffectiveOn = dto.EffectiveOn,
        HasFio = dto.HasFio,
        HasPosition = dto.HasPosition,
        HasSignature = dto.HasSignature,
        SignerName = dto.SignerName,
        SignerPosition = dto.SignerPosition,
        SignatureStatus = dto.SignatureStatus,
        RepealKind = dto.RepealKind,
        HasCofinancing = dto.HasCofinancing,
        HasDate = dto.HasDate,
        HasNumber = dto.HasNumber,
        HasPlace = dto.HasPlace,
        HasBasis = dto.HasBasis,
        ReadStatus = dto.ReadStatus
    };

    /// <summary>
    /// Собирает DTO паспорта.
    /// </summary>
    public static AnalyticsExtractionDto ToExtractionDto(FactExtraction extraction) => new()
    {
        CheckId = extraction.CheckId,
        ActType = extraction.ActType,
        EffectiveText = extraction.EffectiveText,
        EffectiveOn = extraction.EffectiveOn,
        HasFio = extraction.HasFio,
        HasPosition = extraction.HasPosition,
        HasSignature = extraction.HasSignature,
        SignerName = extraction.SignerName,
        SignerPosition = extraction.SignerPosition,
        SignatureStatus = extraction.SignatureStatus,
        RepealKind = extraction.RepealKind,
        HasCofinancing = extraction.HasCofinancing,
        HasDate = extraction.HasDate,
        HasNumber = extraction.HasNumber,
        HasPlace = extraction.HasPlace,
        HasBasis = extraction.HasBasis,
        ReadStatus = extraction.ReadStatus
    };

    /// <summary>
    /// Собирает решение из DTO.
    /// </summary>
    public static FactDecision ToDecision(AnalyticsDecisionDto dto) => new()
    {
        DecisionId = dto.DecisionId,
        ProjectId = dto.ProjectId,
        VersionId = dto.VersionId,
        UserId = dto.UserId,
        RouteRoleId = dto.RouteRoleId,
        DecidedAt = dto.DecidedAt,
        Decision = dto.Decision
    };

    /// <summary>
    /// Собирает DTO решения.
    /// </summary>
    public static AnalyticsDecisionDto ToDecisionDto(FactDecision decision) => new()
    {
        DecisionId = decision.DecisionId,
        ProjectId = decision.ProjectId,
        VersionId = decision.VersionId,
        UserId = decision.UserId,
        RouteRoleId = decision.RouteRoleId,
        DecidedAt = decision.DecidedAt,
        Decision = decision.Decision
    };
}
