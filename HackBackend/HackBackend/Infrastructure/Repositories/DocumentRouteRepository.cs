using System.Text.Json;
using Application.RepositoryAbstruct;
using Domain.ModelsEntity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

/// <summary>
/// Хранит одну схему маршрута в JSON.
/// </summary>
public class DocumentRouteRepository(HackBackendDbContext db) : IDocumentRouteRepository
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// Возвращает сохранённый граф.
    /// </summary>
    public async Task<DocumentRouteGraph?> GetAsync(CancellationToken cancellationToken = default)
    {
        var row = await db.DocumentRoutes.AsNoTracking()
            .OrderBy(route => route.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (row is null || string.IsNullOrWhiteSpace(row.Payload))
            return null;

        return JsonSerializer.Deserialize<DocumentRouteGraph>(row.Payload, Json);
    }

    /// <summary>
    /// Записывает граф в единственную строку схемы.
    /// </summary>
    public async Task SaveAsync(DocumentRouteGraph graph, CancellationToken cancellationToken = default)
    {
        var payload = JsonSerializer.Serialize(graph, Json);
        var row = await db.DocumentRoutes.OrderBy(route => route.Id).FirstOrDefaultAsync(cancellationToken);
        if (row is null)
        {
            db.DocumentRoutes.Add(new DocumentRoute
            {
                Payload = payload,
                UpdatedAt = DateTime.UtcNow
            });
        }
        else
        {
            row.Payload = payload;
            row.UpdatedAt = DateTime.UtcNow;
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
