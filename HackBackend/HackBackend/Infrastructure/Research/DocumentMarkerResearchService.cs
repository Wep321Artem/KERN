using System.Net.Http.Json;
using System.Text.Json;
using Application.DTO;
using Application.Mapping;
using Application.RepositoryAbstruct;
using Application.ServicesAbstractions;
using Domain.ModelsEntity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Research;

/// <summary>
/// Каждый день в 00:00 местного времени сверяет папку датасета с полем FileName
/// и записывает в DocumentMarkers только те карточки, которых ещё нет.
/// </summary>
public class DocumentMarkerResearchService(
    IServiceScopeFactory scopeFactory,
    IHttpClientFactory httpClientFactory,
    IHostEnvironment environment,
    IOptionsMonitor<DocumentResearchOptions> options,
    ILogger<DocumentMarkerResearchService> logger) : BackgroundService
{
    /// <summary>
    /// Имя клиента HTTP, которым уходит список имён файлов.
    /// </summary>
    public const string HttpClientName = "DocumentMarkerResearch";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// Ждёт ближайшую полночь и запускает сверку. Ошибка одной ночи не останавливает службу.
    /// </summary>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var delay = DelayUntilMidnight(DateTime.Now);
                logger.LogInformation(
                    "Проверка файлов датасета запланирована на {RunAt:yyyy-MM-dd HH:mm}.",
                    DateTime.Now.Add(delay));
                await Task.Delay(delay, stoppingToken);
                await ResearchAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Ночная проверка файлов датасета не выполнена.");
            }
        }
    }

    /// <summary>
    /// Собирает имена файлов, которых нет в DocumentMarkers, отправляет их в API и сохраняет ответ.
    /// </summary>
    private async Task ResearchAsync(CancellationToken cancellationToken)
    {
        var settings = options.CurrentValue;
        var folder = ResolveFolder(settings.DatasetFolder);
        if (folder is null)
            return;

        await using var scope = scopeFactory.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IDocumentMarkerRepository>();
        var documents = scope.ServiceProvider.GetRequiredService<IDocumentMarkerService>();

        var knownNames = await repository.GetFileNamesAsync(cancellationToken);
        var missing = FindMissingFileNames(folder, knownNames);
        if (missing.Count == 0)
        {
            logger.LogInformation("В папке датасета нет файлов без карточки DocumentMarker.");
            return;
        }

        if (!Uri.TryCreate(settings.ApiUrl, UriKind.Absolute, out var apiUri))
        {
            logger.LogWarning(
                "Адрес API исследования пуст, список из {Count} файлов не отправлен.",
                missing.Count);
            return;
        }

        logger.LogInformation("Отправляю {Count} имён файлов на исследование.", missing.Count);
        var received = await RequestMarkersAsync(apiUri, missing, cancellationToken);

        var freshNames = await repository.GetFileNamesAsync(cancellationToken);
        var toSave = TakeNewMarkers(received, freshNames);
        if (toSave.Count == 0)
        {
            logger.LogInformation("API не вернул новых карточек DocumentMarker.");
            return;
        }

        await documents.AddRangeAsync(toSave, cancellationToken);
        logger.LogInformation("В DocumentMarkers записано карточек: {Count}.", toSave.Count);
    }

    /// <summary>
    /// Превращает настройку папки в абсолютный путь. Пустой или отсутствующий каталог пропускается.
    /// </summary>
    private string? ResolveFolder(string? configuredPath)
    {
        if (string.IsNullOrWhiteSpace(configuredPath))
        {
            logger.LogWarning("Папка датасета не задана, ночная проверка пропущена.");
            return null;
        }

        var folder = Path.IsPathRooted(configuredPath)
            ? configuredPath
            : Path.Combine(environment.ContentRootPath, configuredPath);

        if (!Directory.Exists(folder))
        {
            logger.LogWarning("Папка датасета {Folder} не найдена, ночная проверка пропущена.", folder);
            return null;
        }

        return folder;
    }

    /// <summary>
    /// Отправляет JSON-массив имён и читает один объект либо массив карточек.
    /// </summary>
    private async Task<List<CreateDocumentMarkerDto>> RequestMarkersAsync(
        Uri apiUri,
        List<string> fileNames,
        CancellationToken cancellationToken)
    {
        var client = httpClientFactory.CreateClient(HttpClientName);
        using var response = await client.PostAsJsonAsync(apiUri, fileNames, JsonOptions, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            logger.LogError(
                "API исследования вернул {StatusCode}. {Body}",
                (int)response.StatusCode,
                Trim(body));
            return [];
        }

        return ReadMarkers(body);
    }

    /// <summary>
    /// Принимает и одну карточку, и массив карточек.
    /// </summary>
    private static List<CreateDocumentMarkerDto> ReadMarkers(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        if (root.ValueKind == JsonValueKind.Array)
        {
            return root.Deserialize<List<CreateDocumentMarkerDto>>(JsonOptions)?
                .Where(item => item is not null)
                .ToList() ?? [];
        }

        if (root.ValueKind == JsonValueKind.Object)
        {
            var item = root.Deserialize<CreateDocumentMarkerDto>(JsonOptions);
            return item is null ? [] : [item];
        }

        throw new InvalidOperationException("Ответ исследования документов должен быть объектом или массивом.");
    }

    /// <summary>
    /// Оставляет карточки с именем файла, которого ещё нет в базе. Повтор того же имени не записывается.
    /// </summary>
    private static List<DocumentMarker> TakeNewMarkers(
        IReadOnlyList<CreateDocumentMarkerDto> received,
        IEnumerable<string> existingNames)
    {
        var known = ToNameSet(existingNames);
        var markers = new List<DocumentMarker>();

        foreach (var item in received)
        {
            var marker = DocumentMarkerMapper.ToModel(item);
            if (string.IsNullOrEmpty(marker.FileName) || !known.Add(marker.FileName))
                continue;

            markers.Add(marker);
        }

        return markers;
    }

    /// <summary>
    /// Имена файлов папки, включая вложенные каталоги, которых нет в поле FileName.
    /// </summary>
    private static List<string> FindMissingFileNames(string folder, IEnumerable<string> existingNames)
    {
        var known = ToNameSet(existingNames);
        var missing = new List<string>();

        foreach (var path in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
        {
            var name = Path.GetFileName(path);
            if (string.IsNullOrEmpty(name) || !known.Add(name))
                continue;

            missing.Add(name);
        }

        return missing;
    }

    /// <summary>
    /// Имена без пустых значений. Повтор в другом регистре считается тем же файлом.
    /// </summary>
    private static HashSet<string> ToNameSet(IEnumerable<string> names)
    {
        var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var name in names)
        {
            if (!string.IsNullOrWhiteSpace(name))
                known.Add(name.Trim());
        }

        return known;
    }

    /// <summary>
    /// Сколько ждать до следующей полуночи местного времени.
    /// </summary>
    private static TimeSpan DelayUntilMidnight(DateTime now)
    {
        var delay = now.Date.AddDays(1) - now;
        return delay <= TimeSpan.Zero ? TimeSpan.FromDays(1) : delay;
    }

    private static string Trim(string body) => body.Length > 500 ? body[..500] : body;
}
