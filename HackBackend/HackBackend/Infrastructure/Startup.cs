using Application.AuthAbstractions;
using Application.RepositoryAbstruct;
using Application.ServicesAbstractions;
using Infrastructure.Analytics;
using Infrastructure.Auth;
using Infrastructure.Documents;
using Infrastructure.Repositories;
using Infrastructure.Research;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure;

/// <summary>
/// Регистрация базы и инфраструктурных сервисов авторизации.
/// </summary>
public static class Startup
{
    /// <summary>
    /// Регистрирует PostgreSQL, репозиторий пользователей, хешер паролей и выпуск JWT.
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("HackBackend");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("Строка подключения HackBackend не задана.");

        services.AddDbContext<HackBackendDbContext>(options =>
            options.UseNpgsql(connectionString));

        var analyticsConnection = configuration.GetConnectionString(AnalyticsDbContext.ConnectionStringName);
        if (string.IsNullOrWhiteSpace(analyticsConnection))
            throw new InvalidOperationException("Строка подключения HackBackendAnalytics не задана.");

        services.AddDbContext<AnalyticsDbContext>(options =>
            options.UseNpgsql(analyticsConnection));

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IOrganizationStructureRepository, OrganizationStructureRepository>();
        services.AddScoped<IDocumentMarkerRepository, DocumentMarkerRepository>();
        services.AddScoped<IDraftRepository, DraftRepository>();
        services.AddScoped<IDocumentRouteRepository, DocumentRouteRepository>();
        services.AddScoped<IAnalyticsRepository, AnalyticsRepository>();
        services.AddScoped<IUserActivityWriter, UserActivityWriter>();
        services.AddSingleton<IPdfReader, PdfPigReader>();
        services.AddScoped<IJwtProvider, JwtProvider>();
        services.AddScoped<IPasswordHasher, PasswordHasher>();

        services.Configure<DocumentResearchOptions>(configuration.GetSection(DocumentResearchOptions.SectionName));
        services.AddHttpClient(DocumentMarkerResearchService.HttpClientName, client =>
        {
            client.Timeout = TimeSpan.FromMinutes(30);
        });
        services.AddHostedService<DocumentMarkerResearchService>();

        services.Configure<AnalyticsExtractOptions>(configuration.GetSection(AnalyticsExtractOptions.SectionName));
        services.AddHttpClient(AnalyticsExtractService.HttpClientName, client =>
        {
            client.Timeout = TimeSpan.FromMinutes(30);
        });
        services.AddSingleton<AnalyticsExtractService>();
        services.AddHostedService(provider => provider.GetRequiredService<AnalyticsExtractService>());

        services.Configure<DocumentHintsOptions>(configuration.GetSection(DocumentHintsOptions.SectionName));
        services.AddHttpClient(DocumentHintsClient.HttpClientName, client =>
        {
            client.Timeout = TimeSpan.FromMinutes(3);
        });
        services.AddSingleton<DocumentHintsClient>();
        return services;
    }
}
