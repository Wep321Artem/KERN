using System.Text.RegularExpressions;
using Domain.ModelsEntity;

namespace Application.Services.Documents;

/// <summary>
/// Правила проверки комплекта по тексту PDF и именам уже загруженных файлов.
/// </summary>
public static class DocumentPackageInspector
{
    private static readonly Regex PdfReference = new(
        @"(?i)(?<![\p{L}\p{N}_])([\p{L}\p{N}][\p{L}\p{N}_\- ]{0,80}\.pdf)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>
    /// Собирает замечания и короткую формулировку.
    /// </summary>
    public static PackageCheck Inspect(string fileName, string firstPageText, string documentText, IReadOnlyCollection<string> otherFileNames)
    {
        var findings = new List<DocumentCheckFinding>();
        var others = otherFileNames.Where(name => !string.IsNullOrWhiteSpace(name)).ToList();

        if (!IsAnnex(fileName) && !others.Any(IsAnnex) && (IsStatement(fileName, documentText) || MentionsAnnex(documentText)))
        {
            findings.Add(new DocumentCheckFinding
            {
                Kind = CheckKinds.Missing,
                Message = "Нет приложения к заявлению."
            });
        }

        var known = new HashSet<string>(others.Append(fileName).Select(Normalize), StringComparer.OrdinalIgnoreCase);
        foreach (var reference in PdfReference.Matches(documentText).Select(match => match.Groups[1].Value.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Take(5))
        {
            if (known.Contains(Normalize(reference)))
                continue;

            findings.Add(new DocumentCheckFinding
            {
                Kind = CheckKinds.Reference,
                Message = Fit($"Ссылка на «{reference}» не найдена.")
            });
        }

        if (string.IsNullOrWhiteSpace(firstPageText))
        {
            findings.Add(new DocumentCheckFinding
            {
                Kind = CheckKinds.Header,
                Message = "Шапку нужно сверить."
            });
        }

        return new PackageCheck(Summary(findings), findings);
    }

    private static string Summary(IReadOnlyList<DocumentCheckFinding> findings)
    {
        if (findings.Count == 0)
            return "Замечаний нет.";
        if (findings.Any(finding => finding.Kind == CheckKinds.Missing))
            return "В комплекте не хватает приложения.";
        if (findings.Any(finding => finding.Kind == CheckKinds.Reference))
            return "В комплекте есть битая ссылка.";
        return "Шапку нужно сверить.";
    }

    private static bool IsStatement(string fileName, string text)
        => Contains(fileName, "заявлен") || Contains(text, "заявлен");

    private static bool IsAnnex(string fileName) => Contains(fileName, "приложен");

    private static bool MentionsAnnex(string text) => Contains(text, "приложени");

    private static bool Contains(string value, string fragment)
        => value.Contains(fragment, StringComparison.OrdinalIgnoreCase);

    private static string Normalize(string fileName) => fileName.Trim();

    private static string Fit(string message) => message.Length <= 500 ? message : message[..500];
}

/// <summary>
/// Результат проверки одного файла.
/// </summary>
public sealed record PackageCheck(string Summary, IReadOnlyList<DocumentCheckFinding> Findings);
