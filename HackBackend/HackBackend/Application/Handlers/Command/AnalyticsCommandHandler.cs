using Application.CommandModels.Analytics;
using Application.DTO;
using Application.Mapping;
using Application.ServicesAbstractions;
using MediatR;

namespace Application.Handlers.Command;

/// <summary>
/// Принимает команды аналитики, переводит DTO в модели и вызывает сервис.
/// </summary>
public class AnalyticsCommandHandler(IAnalyticsService analytics) :
    IRequestHandler<CreateAnalyticsProjectCommand, AnalyticsProjectDto>,
    IRequestHandler<UpdateAnalyticsProjectCommand, AnalyticsProjectDto>,
    IRequestHandler<DeleteAnalyticsProjectCommand>,
    IRequestHandler<CreateAnalyticsVersionCommand, AnalyticsVersionDto>,
    IRequestHandler<UpdateAnalyticsVersionCommand, AnalyticsVersionDto>,
    IRequestHandler<DeleteAnalyticsVersionCommand>,
    IRequestHandler<CreateAnalyticsCheckCommand, AnalyticsCheckDto>,
    IRequestHandler<UpdateAnalyticsCheckCommand, AnalyticsCheckDto>,
    IRequestHandler<DeleteAnalyticsCheckCommand>,
    IRequestHandler<CreateAnalyticsFindingCommand, AnalyticsFindingDto>,
    IRequestHandler<UpdateAnalyticsFindingCommand, AnalyticsFindingDto>,
    IRequestHandler<DeleteAnalyticsFindingCommand>,
    IRequestHandler<CreateAnalyticsExtractionCommand, AnalyticsExtractionDto>,
    IRequestHandler<UpdateAnalyticsExtractionCommand, AnalyticsExtractionDto>,
    IRequestHandler<DeleteAnalyticsExtractionCommand>,
    IRequestHandler<CreateAnalyticsDecisionCommand, AnalyticsDecisionDto>,
    IRequestHandler<UpdateAnalyticsDecisionCommand, AnalyticsDecisionDto>,
    IRequestHandler<DeleteAnalyticsDecisionCommand>,
    IRequestHandler<IngestAnalyticsCommand, AnalyticsIngestResultDto>,
    IRequestHandler<SaveAnalyticsMetricsCommand, AnalyticsMetricsResultDto>
{
    /// <summary>
    /// Создаёт проект.
    /// </summary>
    public async Task<AnalyticsProjectDto> Handle(CreateAnalyticsProjectCommand request, CancellationToken cancellationToken)
    {
        var saved = await analytics.AddProjectAsync(AnalyticsMapper.ToProject(request.Project), cancellationToken);
        return AnalyticsMapper.ToProjectDto(saved);
    }

    /// <summary>
    /// Обновляет проект.
    /// </summary>
    public async Task<AnalyticsProjectDto> Handle(UpdateAnalyticsProjectCommand request, CancellationToken cancellationToken)
    {
        var saved = await analytics.UpdateProjectAsync(AnalyticsMapper.ToProject(request.Project), cancellationToken);
        return AnalyticsMapper.ToProjectDto(saved);
    }

    /// <summary>
    /// Удаляет проект.
    /// </summary>
    public async Task Handle(DeleteAnalyticsProjectCommand request, CancellationToken cancellationToken)
        => await analytics.DeleteProjectAsync(request.ProjectId, cancellationToken);

    /// <summary>
    /// Создаёт редакцию.
    /// </summary>
    public async Task<AnalyticsVersionDto> Handle(CreateAnalyticsVersionCommand request, CancellationToken cancellationToken)
    {
        var saved = await analytics.AddVersionAsync(AnalyticsMapper.ToVersion(request.Version), cancellationToken);
        return AnalyticsMapper.ToVersionDto(saved);
    }

    /// <summary>
    /// Обновляет редакцию.
    /// </summary>
    public async Task<AnalyticsVersionDto> Handle(UpdateAnalyticsVersionCommand request, CancellationToken cancellationToken)
    {
        var saved = await analytics.UpdateVersionAsync(AnalyticsMapper.ToVersion(request.Version), cancellationToken);
        return AnalyticsMapper.ToVersionDto(saved);
    }

    /// <summary>
    /// Удаляет редакцию.
    /// </summary>
    public async Task Handle(DeleteAnalyticsVersionCommand request, CancellationToken cancellationToken)
        => await analytics.DeleteVersionAsync(request.VersionId, cancellationToken);

    /// <summary>
    /// Создаёт прогон проверки.
    /// </summary>
    public async Task<AnalyticsCheckDto> Handle(CreateAnalyticsCheckCommand request, CancellationToken cancellationToken)
    {
        var saved = await analytics.AddCheckAsync(AnalyticsMapper.ToCheck(request.Check), cancellationToken);
        return AnalyticsMapper.ToCheckDto(saved);
    }

    /// <summary>
    /// Обновляет прогон проверки.
    /// </summary>
    public async Task<AnalyticsCheckDto> Handle(UpdateAnalyticsCheckCommand request, CancellationToken cancellationToken)
    {
        var saved = await analytics.UpdateCheckAsync(AnalyticsMapper.ToCheck(request.Check), cancellationToken);
        return AnalyticsMapper.ToCheckDto(saved);
    }

    /// <summary>
    /// Удаляет прогон проверки.
    /// </summary>
    public async Task Handle(DeleteAnalyticsCheckCommand request, CancellationToken cancellationToken)
        => await analytics.DeleteCheckAsync(request.CheckId, cancellationToken);

    /// <summary>
    /// Создаёт замечание.
    /// </summary>
    public async Task<AnalyticsFindingDto> Handle(CreateAnalyticsFindingCommand request, CancellationToken cancellationToken)
    {
        var saved = await analytics.AddFindingAsync(AnalyticsMapper.ToFinding(request.Finding), cancellationToken);
        return AnalyticsMapper.ToFindingDto(saved);
    }

    /// <summary>
    /// Обновляет замечание.
    /// </summary>
    public async Task<AnalyticsFindingDto> Handle(UpdateAnalyticsFindingCommand request, CancellationToken cancellationToken)
    {
        var saved = await analytics.UpdateFindingAsync(AnalyticsMapper.ToFinding(request.Finding), cancellationToken);
        return AnalyticsMapper.ToFindingDto(saved);
    }

    /// <summary>
    /// Удаляет замечание.
    /// </summary>
    public async Task Handle(DeleteAnalyticsFindingCommand request, CancellationToken cancellationToken)
        => await analytics.DeleteFindingAsync(request.FindingId, cancellationToken);

    /// <summary>
    /// Создаёт паспорт прогона.
    /// </summary>
    public async Task<AnalyticsExtractionDto> Handle(CreateAnalyticsExtractionCommand request, CancellationToken cancellationToken)
    {
        var saved = await analytics.AddExtractionAsync(AnalyticsMapper.ToExtraction(request.Extraction), cancellationToken);
        return AnalyticsMapper.ToExtractionDto(saved);
    }

    /// <summary>
    /// Обновляет паспорт прогона.
    /// </summary>
    public async Task<AnalyticsExtractionDto> Handle(UpdateAnalyticsExtractionCommand request, CancellationToken cancellationToken)
    {
        var saved = await analytics.UpdateExtractionAsync(AnalyticsMapper.ToExtraction(request.Extraction), cancellationToken);
        return AnalyticsMapper.ToExtractionDto(saved);
    }

    /// <summary>
    /// Удаляет паспорт прогона.
    /// </summary>
    public async Task Handle(DeleteAnalyticsExtractionCommand request, CancellationToken cancellationToken)
        => await analytics.DeleteExtractionAsync(request.CheckId, cancellationToken);

    /// <summary>
    /// Создаёт решение.
    /// </summary>
    public async Task<AnalyticsDecisionDto> Handle(CreateAnalyticsDecisionCommand request, CancellationToken cancellationToken)
    {
        var saved = await analytics.AddDecisionAsync(AnalyticsMapper.ToDecision(request.Decision), cancellationToken);
        return AnalyticsMapper.ToDecisionDto(saved);
    }

    /// <summary>
    /// Обновляет решение.
    /// </summary>
    public async Task<AnalyticsDecisionDto> Handle(UpdateAnalyticsDecisionCommand request, CancellationToken cancellationToken)
    {
        var saved = await analytics.UpdateDecisionAsync(AnalyticsMapper.ToDecision(request.Decision), cancellationToken);
        return AnalyticsMapper.ToDecisionDto(saved);
    }

    /// <summary>
    /// Удаляет решение.
    /// </summary>
    public async Task Handle(DeleteAnalyticsDecisionCommand request, CancellationToken cancellationToken)
        => await analytics.DeleteDecisionAsync(request.DecisionId, cancellationToken);

    /// <summary>
    /// Записывает акт отчёта.
    /// </summary>
    public Task<AnalyticsIngestResultDto> Handle(IngestAnalyticsCommand request, CancellationToken cancellationToken)
        => analytics.IngestAsync(request.Report, cancellationToken);

    /// <summary>
    /// Записывает метрики пакета.
    /// </summary>
    public Task<AnalyticsMetricsResultDto> Handle(SaveAnalyticsMetricsCommand request, CancellationToken cancellationToken)
        => analytics.SaveMetricsAsync(request.Items, cancellationToken);
}
