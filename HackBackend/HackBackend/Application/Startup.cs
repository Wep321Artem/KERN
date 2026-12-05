using Application.Services.Analytics;
using Application.Services.Documents;
using Application.Services.Drafts;
using Application.Services.OrganizationStructure;
using Application.Services.PermissionService;
using Application.Services.Routes;
using Application.Services.UserService;
using Application.AuthAbstractions;
using Application.ServicesAbstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Application;

/// <summary>
/// Регистрация сервисов прикладного слоя.
/// </summary>
public static class Startup
{
    /// <summary>
    /// Регистрирует MediatR, сервис пользователей и проверку прав.
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(Startup).Assembly));
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IPermissionService, PermissionService>();
        services.AddScoped<IOrganizationStructureService, OrganizationStructureService>();
        services.AddScoped<IDocumentMarkerService, DocumentMarkerService>();
        services.AddScoped<IDraftService, DraftService>();
        services.AddScoped<IDocumentRouteService, DocumentRouteService>();
        services.AddScoped<IAnalyticsService, AnalyticsService>();
        services.AddScoped<IAnalyticsReportService, AnalyticsReportService>();
        return services;
    }
}
