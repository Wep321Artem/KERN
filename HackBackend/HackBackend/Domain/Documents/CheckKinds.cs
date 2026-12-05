namespace Domain.ModelsEntity;

/// <summary>
/// Виды замечаний проверки комплекта.
/// </summary>
public static class CheckKinds
{
    /// <summary>
    /// В комплекте нет нужного документа.
    /// </summary>
    public const string Missing = "missing";

    /// <summary>
    /// Ссылка ведёт на документ, которого нет у пользователя.
    /// </summary>
    public const string Reference = "reference";

    /// <summary>
    /// В файле нет текста, шапку нужно сверить глазами.
    /// </summary>
    public const string Header = "header";
}
