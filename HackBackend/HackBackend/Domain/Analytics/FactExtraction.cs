namespace Domain.Analytics;

/// <summary>
/// Паспорт редакции по одному прогону: тип акта, подпись, реквизиты и читаемость.
/// </summary>
public class FactExtraction
{
    /// <summary>
    /// Прогон. Он же ключ паспорта: один паспорт на прогон.
    /// </summary>
    public int CheckId { get; set; }

    /// <summary>
    /// Тип акта, как его назвала проверка.
    /// </summary>
    public string? ActType { get; set; }

    /// <summary>
    /// Формула вступления в силу.
    /// </summary>
    public string? EffectiveText { get; set; }

    /// <summary>
    /// Дата вступления в силу, если она распознана.
    /// </summary>
    public DateOnly? EffectiveOn { get; set; }

    /// <summary>
    /// В тексте есть ФИО.
    /// </summary>
    public bool HasFio { get; set; }

    /// <summary>
    /// Есть должность подписанта.
    /// </summary>
    public bool HasPosition { get; set; }

    /// <summary>
    /// Есть сама подпись, а не только строка с ФИО.
    /// </summary>
    public bool HasSignature { get; set; }

    /// <summary>
    /// ФИО подписанта, как оно указано в акте.
    /// </summary>
    public string? SignerName { get; set; }

    /// <summary>
    /// Должность подписанта, как она указана в акте.
    /// </summary>
    public string? SignerPosition { get; set; }

    /// <summary>
    /// confirmed, electronic или unknown. Пусто, если блок подписания ещё не разбирали.
    /// </summary>
    public string? SignatureStatus { get; set; }

    /// <summary>
    /// none, full или partial. Один акт учитывается одним значением.
    /// </summary>
    public string RepealKind { get; set; } = "none";

    /// <summary>
    /// В акте есть условие софинансирования. Несколько сумм сами по себе его не означают.
    /// </summary>
    public bool HasCofinancing { get; set; }

    /// <summary>
    /// Есть дата документа.
    /// </summary>
    public bool HasDate { get; set; }

    /// <summary>
    /// Есть номер.
    /// </summary>
    public bool HasNumber { get; set; }

    /// <summary>
    /// Есть место издания.
    /// </summary>
    public bool HasPlace { get; set; }

    /// <summary>
    /// Есть основание.
    /// </summary>
    public bool HasBasis { get; set; }

    /// <summary>
    /// text, если текст прочитан, иначе scan_unreadable.
    /// </summary>
    public string ReadStatus { get; set; } = string.Empty;
}
