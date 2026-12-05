using System.Text.Json.Serialization;

namespace Application.DTO;

/// <summary>
/// Текст черновика для подсказок «Умного Т9».
/// </summary>
public class SuggestHintsRequestDto
{
    /// <summary>
    /// Текст до каретки. Сервер берёт последние 500 символов.
    /// </summary>
    [JsonPropertyName("current_text")]
    public string? CurrentText { get; set; }

    /// <summary>
    /// Пауза ввода на клиенте, мс. Возвращается в ответе, чтобы клиент держал один интервал.
    /// </summary>
    [JsonPropertyName("debounce_ms")]
    public int? DebounceMs { get; set; }
}

/// <summary>
/// Подсказки по черновику: дубль в своём архиве и практика других регионов.
/// </summary>
public class SuggestHintsResponseDto
{
    /// <summary>
    /// ok, short — текста мало, warming — модель грузится, model_unavailable, unavailable — КантДок не ответил.
    /// </summary>
    [JsonPropertyName("status")]
    public string Status { get; set; } = "ok";

    [JsonPropertyName("debounce_ms")]
    public int DebounceMs { get; set; }

    [JsonPropertyName("threshold")]
    public double Threshold { get; set; }

    [JsonPropertyName("query_chars")]
    public int QueryChars { get; set; }

    [JsonPropertyName("took_ms")]
    public int TookMs { get; set; }

    [JsonPropertyName("local_duplicates")]
    public List<LocalDuplicateDto> LocalDuplicates { get; set; } = [];

    [JsonPropertyName("regional_practices")]
    public List<RegionalPracticeDto> RegionalPractices { get; set; } = [];
}

/// <summary>
/// Похожий абзац из архива своего региона.
/// </summary>
public class LocalDuplicateDto
{
    [JsonPropertyName("file")]
    public string File { get; set; } = string.Empty;

    [JsonPropertyName("page")]
    public int Page { get; set; }

    [JsonPropertyName("text")]
    public string Text { get; set; } = string.Empty;

    /// <summary>
    /// Схожесть 0..1, порог 0.78.
    /// </summary>
    [JsonPropertyName("similarity")]
    public double Similarity { get; set; }

    /// <summary>
    /// Исходный косинус e5-small.
    /// </summary>
    [JsonPropertyName("cosine")]
    public double Cosine { get; set; }
}

/// <summary>
/// Похожий абзац из папки актов других регионов.
/// </summary>
public class RegionalPracticeDto : LocalDuplicateDto
{
    [JsonPropertyName("region")]
    public string Region { get; set; } = string.Empty;

    /// <summary>
    /// Регион в предложном падеже: «в Смоленской области».
    /// </summary>
    [JsonPropertyName("where")]
    public string Where { get; set; } = string.Empty;

    [JsonPropertyName("kind")]
    public string Kind { get; set; } = string.Empty;

    [JsonPropertyName("number")]
    public string Number { get; set; } = string.Empty;

    [JsonPropertyName("date")]
    public string Date { get; set; } = string.Empty;

    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("topic")]
    public string Topic { get; set; } = string.Empty;

    [JsonPropertyName("source")]
    public string Source { get; set; } = string.Empty;
}

/// <summary>
/// Фрагмент чужого региона, который нужно переписать под свой.
/// </summary>
public class AdaptHintRequestDto
{
    [JsonPropertyName("file")]
    public string? File { get; set; }

    [JsonPropertyName("text")]
    public string? Text { get; set; }
}

/// <summary>
/// Фрагмент, переписанный под свой регион.
/// </summary>
public class AdaptHintResponseDto
{
    [JsonPropertyName("text")]
    public string Text { get; set; } = string.Empty;

    /// <summary>
    /// llm — переписала qwen2.5:7b, rules — модель недоступна, заменены названия региона и органов.
    /// </summary>
    [JsonPropertyName("mode")]
    public string Mode { get; set; } = string.Empty;

    [JsonPropertyName("source_region")]
    public string SourceRegion { get; set; } = string.Empty;

    [JsonPropertyName("target_region")]
    public string TargetRegion { get; set; } = string.Empty;
}
