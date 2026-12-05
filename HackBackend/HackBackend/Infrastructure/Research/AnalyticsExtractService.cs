using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Research;

/// <summary>
/// Будит КантДок: тот читает индекс и векторы, затем сам пишет факты в API аналитики.
/// </summary>
public class AnalyticsExtractService(
    IHttpClientFactory httpClientFactory,
    IOptionsMonitor<AnalyticsExtractOptions> options,
    ILogger<AnalyticsExtractService> logger) : BackgroundService
{
    /// <summary>
    /// Имя HTTP-клиента.
    /// </summary>
    public const string HttpClientName = "AnalyticsExtract";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly SemaphoreSlim _gate = new(1, 1);

    /// <summary>
    /// Запускает разбор сразу. Если он уже идёт, не ждёт второй очереди.
    /// </summary>
    public async Task<AnalyticsExtractRun> RunNowAsync(CancellationToken cancellationToken)
    {
        if (!await _gate.WaitAsync(TimeSpan.Zero, cancellationToken))
            return new AnalyticsExtractRun(409, "Разбор уже выполняется.");

        try
        {
            return await ExtractAsync(cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>
    /// Один прогон вскоре после старта, затем каждую местную полночь.
    /// </summary>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(20), stoppingToken);
            await RunSharedAsync(stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            return;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Первый разбор архива для отчётов не выполнен.");
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var delay = DelayUntilMidnight(DateTime.Now);
                logger.LogInformation("Разбор архива для отчётов запланирован на {RunAt:yyyy-MM-dd HH:mm}.", DateTime.Now.Add(delay));
                await Task.Delay(delay, stoppingToken);
                await RunSharedAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Ночной разбор архива для отчётов не выполнен.");
            }
        }
    }

    /// <summary>
    /// Ждёт, если ручной запуск ещё не закончился, и затем шлёт запрос.
    /// </summary>
    private async Task RunSharedAsync(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            await ExtractAsync(cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>
    /// Отправляет лимит файлов в КантДок. Ответ — сколько актов записано.
    /// </summary>
    private async Task<AnalyticsExtractRun> ExtractAsync(CancellationToken cancellationToken)
    {
        var settings = options.CurrentValue;
        if (!Uri.TryCreate(settings.ApiUrl, UriKind.Absolute, out var apiUri))
        {
            logger.LogWarning("Адрес разбора архива пуст, задача отчётов пропущена.");
            return new AnalyticsExtractRun(400, "Адрес разбора архива не задан.");
        }

        var limit = Math.Clamp(settings.Limit, 1, 2000);
        var modelLimit = Math.Clamp(settings.ModelLimit, 0, limit);
        logger.LogInformation("Запускаю разбор архива: до {Limit} файлов, модель на {ModelLimit}.", limit, modelLimit);
        var client = httpClientFactory.CreateClient(HttpClientName);
        using var response = await client.PostAsJsonAsync(
            apiUri,
            new { limit, modelLimit },
            JsonOptions,
            cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            logger.LogError("КантДок вернул {StatusCode} на разбор архива. {Body}", (int)response.StatusCode, Trim(body));
            return new AnalyticsExtractRun((int)response.StatusCode, body);
        }

        logger.LogInformation("Разбор архива завершён: {Body}", Trim(body));
        return new AnalyticsExtractRun((int)response.StatusCode, body);
    }

    private static TimeSpan DelayUntilMidnight(DateTime now)
    {
        var delay = now.Date.AddDays(1) - now;
        return delay <= TimeSpan.Zero ? TimeSpan.FromDays(1) : delay;
    }

    private static string Trim(string body) => body.Length > 500 ? body[..500] : body;
}

/// <summary>
/// Ответ одного принудительного или ночного запуска.
/// </summary>
public sealed record AnalyticsExtractRun(int StatusCode, string Body);
