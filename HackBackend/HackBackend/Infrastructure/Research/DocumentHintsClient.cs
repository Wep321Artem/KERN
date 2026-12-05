using System.Net.Http.Json;
using System.Text.Json;
using Application.DTO;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Research;

/// <summary>
/// Ходит в КантДок за подсказками: e5-small по своему архиву и по папке актов других регионов.
/// </summary>
public class DocumentHintsClient(
    IHttpClientFactory httpClientFactory,
    IOptionsMonitor<DocumentHintsOptions> options,
    ILogger<DocumentHintsClient> logger)
{
    /// <summary>
    /// Имя HTTP-клиента.
    /// </summary>
    public const string HttpClientName = "DocumentHints";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// Последние символы черновика, начиная с целого слова.
    /// </summary>
    public string Tail(string? text)
    {
        var clean = string.Join(' ', (text ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        var limit = Math.Clamp(options.CurrentValue.QueryChars, 300, 2000);
        if (clean.Length <= limit)
            return clean;

        var tail = clean[^limit..];
        var space = tail.IndexOf(' ');
        return space >= 0 && space < tail.Length - 1 ? tail[(space + 1)..] : tail;
    }

    /// <summary>
    /// Подсказки по хвосту черновика. Если КантДок молчит, возвращает статус unavailable, а не ошибку.
    /// </summary>
    public async Task<SuggestHintsResponseDto> SuggestAsync(string tail, CancellationToken cancellationToken)
    {
        var settings = options.CurrentValue;
        if (string.IsNullOrWhiteSpace(settings.BaseUrl))
            return new SuggestHintsResponseDto { Status = "unavailable" };

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(Math.Max(settings.SuggestTimeoutSeconds, 1)));
        try
        {
            var client = httpClientFactory.CreateClient(HttpClientName);
            using var response = await client.PostAsJsonAsync(
                Url(settings, "api/hints/suggest"), new { current_text = tail }, JsonOptions, timeout.Token);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("КантДок не дал подсказок: {Status}.", (int)response.StatusCode);
                return new SuggestHintsResponseDto { Status = "unavailable" };
            }

            return await response.Content.ReadFromJsonAsync<SuggestHintsResponseDto>(JsonOptions, timeout.Token)
                   ?? new SuggestHintsResponseDto { Status = "unavailable" };
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException
                                              || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            logger.LogWarning(exception, "КантДок недоступен для подсказок.");
            return new SuggestHintsResponseDto { Status = "unavailable" };
        }
    }

    /// <summary>
    /// Переписывает фрагмент другого региона под свой. Ошибка возвращается текстом для пользователя.
    /// </summary>
    public async Task<(AdaptHintResponseDto? Result, int StatusCode, string Error)> AdaptAsync(
        string file, string text, CancellationToken cancellationToken)
    {
        var settings = options.CurrentValue;
        if (string.IsNullOrWhiteSpace(settings.BaseUrl))
            return (null, 503, "Сервис подсказок не настроен.");

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(Math.Max(settings.AdaptTimeoutSeconds, 5)));
        try
        {
            var client = httpClientFactory.CreateClient(HttpClientName);
            using var response = await client.PostAsJsonAsync(
                Url(settings, "api/hints/adapt"), new { file, text }, JsonOptions, timeout.Token);
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<AdaptHintResponseDto>(JsonOptions, timeout.Token);
                return result is null || string.IsNullOrWhiteSpace(result.Text)
                    ? (null, 502, "Сервис подсказок вернул пустой текст.")
                    : (result, 200, string.Empty);
            }

            if ((int)response.StatusCode == 422)
                return (null, 400, await DetailAsync(response, timeout.Token) ?? "Фрагмент не удалось адаптировать.");

            logger.LogWarning("КантДок не адаптировал фрагмент: {Status}.", (int)response.StatusCode);
            return (null, 502, "Сервис подсказок не смог адаптировать фрагмент.");
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException
                                              || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            logger.LogWarning(exception, "КантДок недоступен для адаптации.");
            return (null, 502, "Сервис подсказок недоступен.");
        }
    }

    private static string Url(DocumentHintsOptions settings, string path)
        => settings.BaseUrl.TrimEnd('/') + "/" + path;

    private static async Task<string?> DetailAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            return document.RootElement.TryGetProperty("detail", out var detail) && detail.ValueKind == JsonValueKind.String
                ? detail.GetString()
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
