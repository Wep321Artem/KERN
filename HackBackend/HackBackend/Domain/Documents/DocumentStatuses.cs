namespace Domain.ModelsEntity;

/// <summary>
/// Состояния карточки документа, которые понимает экран списка.
/// </summary>
public static class DocumentStatuses
{
    /// <summary>
    /// Документ на проверке или с замечаниями.
    /// </summary>
    public const string Review = "review";

    /// <summary>
    /// Замечаний по комплекту нет.
    /// </summary>
    public const string Checked = "checked";
}
