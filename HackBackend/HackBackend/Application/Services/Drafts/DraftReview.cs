using System.Net;
using System.Text.RegularExpressions;
using Application.DTO;

namespace Application.Services.Drafts;

/// <summary>
/// Считает балл черновика по фиксированным правилам, без внешней модели.
/// </summary>
public static partial class DraftReview
{
    private const int MaxIssues = 40;

    /// <summary>
    /// Оценивает HTML черновика.
    /// </summary>
    public static DraftReviewDto Evaluate(string? html)
    {
        var text = Plain(html);
        var passport = Passport(text);
        if (string.IsNullOrWhiteSpace(text))
        {
            return new DraftReviewDto
            {
                Score = 100,
                Verdict = "ready",
                Passport = passport,
                Issues = [],
            };
        }

        var issues = Issues(text);
        var critical = issues.Count(item => item.Kind == "critical");
        var other = issues.Count - critical;
        var score = Math.Clamp(100 - critical * 20 - other * 10, 0, 100);
        return new DraftReviewDto
        {
            Score = score,
            Verdict = score >= 85 ? "ready" : "needs_work",
            Passport = passport,
            Issues = issues,
        };
    }

    private static List<DraftIssueDto> Issues(string text)
    {
        var found = new List<Hit>();
        var order = 0;
        void Add(Match match, string kind, string? suggestion, string note)
        {
            if (!match.Success || match.Length == 0)
                return;
            found.Add(new Hit(order++, match.Index, match.Index + match.Length, match.Value, kind, suggestion, note));
        }

        if (!ControlClause().IsMatch(text))
        {
            var quote = text.Trim();
            if (quote.Length > 80)
                quote = quote[..80].Trim();
            found.Add(new Hit(order++, -1, -1, quote, "critical", null, "Нет пункта о контроле за исполнением."));
        }

        foreach (var match in Repealed().Matches(text).Cast<Match>())
            Add(match, "critical", null, "Есть ссылка на акт, который мог утратить силу.");
        foreach (var sentence in Sentences().Split(text))
        {
            if (DistinctAmounts(sentence) < 2)
                continue;
            var at = text.IndexOf(sentence, StringComparison.Ordinal);
            if (at < 0)
                continue;
            var quote = sentence.Trim();
            if (quote.Length > 180)
                quote = quote[..180].Trim();
            found.Add(new Hit(order++, at, at + sentence.Length, quote, "critical", null, "В одной формулировке встречаются разные суммы."));
        }
        foreach (var match in Claimed().Matches(text).Cast<Match>())
        {
            if (Feo().IsMatch(text))
                continue;
            Add(match, "critical", null, "В тексте нет финансово-экономического обоснования.");
        }

        order = AddSpelling(text, found, order);
        foreach (var match in DoubleSpace().Matches(text).Cast<Match>())
            Add(match, "space", " ", "Лишний пробел.");
        foreach (var match in SpaceBefore().Matches(text).Cast<Match>())
            Add(match, "space", "", "Пробел перед знаком препинания.");
        foreach (var match in SpaceAfter().Matches(text).Cast<Match>())
            Add(match, "space", "", "Пробел после открывающей скобки или кавычки.");

        foreach (var match in NumberSign().Matches(text).Cast<Match>())
            Add(match, "reference", null, "У ссылки нет номера.");
        foreach (var match in ClauseSign().Matches(text).Cast<Match>())
            Add(match, "reference", null, "После сокращения нет номера пункта, части или статьи.");
        foreach (var match in Annex().Matches(text).Cast<Match>())
            Add(match, "reference", null, "У приложения не указан номер.");
        foreach (var match in BlankSlot().Matches(text).Cast<Match>())
            Add(match, "reference", null, "В ссылке оставлено пустое место.");
        foreach (var match in BrokenLink().Matches(text).Cast<Match>())
            Add(match, "reference", null, "Ссылка выглядит неполной.");
        foreach (var match in OldDate().Matches(text).Cast<Match>())
            Add(match, "reference", null, "Дата раньше 2015 года. Проверьте, что документ ещё действует.");

        var kept = new List<Hit>();
        foreach (var hit in found.OrderBy(item => item.Start).ThenBy(item => item.Order))
        {
            if (kept.Any(item => hit.Start < item.End && hit.End > item.Start))
                continue;
            kept.Add(hit);
            if (kept.Count == MaxIssues)
                break;
        }

        return kept.Select((hit, index) => new DraftIssueDto
        {
            Id = index.ToString("x"),
            Kind = hit.Kind,
            Quote = hit.Quote,
            Suggestion = hit.Suggestion,
            Note = hit.Note,
        }).ToList();
    }

    private static int AddSpelling(string text, List<Hit> found, int order)
    {
        void Take(Match match, string suggestion, string note)
        {
            if (!match.Success || match.Length == 0)
                return;
            found.Add(new Hit(order++, match.Index, match.Index + match.Length, match.Value, "spelling", suggestion, note));
        }

        foreach (var match in Word("статьей").Matches(text).Cast<Match>())
            Take(match, match.Value.Replace("статьей", "статьёй", StringComparison.OrdinalIgnoreCase), "Нужна буква ё: «статьёй».");
        foreach (var match in Word("еще").Matches(text).Cast<Match>())
            Take(match, "ещё", "В служебном тексте лучше «ещё».");
        foreach (var match in Agency().Matches(text).Cast<Match>())
            Take(match, match.Value.Replace("агенств", "агентств", StringComparison.OrdinalIgnoreCase), "Похоже на опечатку: «агентство».");
        foreach (var match in Word("колличество").Matches(text).Cast<Match>())
            Take(match, "количество", "Опечатка: «количество».");
        foreach (var match in Word("следущий").Matches(text).Cast<Match>())
            Take(match, "следующий", "Опечатка: «следующий».");
        foreach (var match in Word("будующее").Matches(text).Cast<Match>())
            Take(match, "будущее", "Опечатка: «будущее».");
        foreach (var match in Word("расчитать").Matches(text).Cast<Match>())
            Take(match, "рассчитать", "Опечатка: «рассчитать».");
        foreach (var match in Word("вообщем").Matches(text).Cast<Match>())
            Take(match, "в общем", "Нужно писать «в общем».");
        foreach (var match in During().Matches(text).Cast<Match>())
            Take(match, "в течение", "О времени пишут «в течение».");
        foreach (var match in Because().Matches(text).Cast<Match>())
            Take(match, "из-за", "Пишется через дефис: «из-за».");
        foreach (var match in Repeated().Matches(text).Cast<Match>())
            Take(match, match.Groups[1].Value, "Слово повторяется подряд.");
        return order;
    }

    private static int DistinctAmounts(string sentence)
    {
        var values = new HashSet<string>(StringComparer.Ordinal);
        foreach (Match match in Amount().Matches(sentence))
        {
            var digits = string.Concat(match.Value.Where(char.IsDigit));
            if (digits.Length > 0)
                values.Add(digits);
        }
        return values.Count;
    }

    private static DraftPassportDto Passport(string text)
    {
        var folded = text.Trim();
        if (folded.Length == 0)
        {
            return new DraftPassportDto();
        }

        var typeMatch = DocType().Match(text);
        var type = typeMatch.Success ? Capitalize(typeMatch.Value) : "Не определён";
        var budget = Amount().Match(text);
        var dates = DateToken().Matches(text).Select(match => match.Value).Distinct().Take(2).ToArray();
        var validity = Validity().Match(text);
        var summary = Spaces().Replace(text, " ").Trim();
        if (summary.Length > 140)
            summary = summary[..140].TrimEnd() + "…";

        return new DraftPassportDto
        {
            Type = type,
            Budget = budget.Success ? Spaces().Replace(budget.Value, " ").Trim() : "Не найден",
            Dates = dates.Length == 0 ? "Не найдены" : string.Join(" — ", dates),
            Validity = validity.Success ? validity.Value : "Не указан",
            Summary = summary.Length == 0 ? "Не указан" : summary,
        };
    }

    private static string Plain(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
            return string.Empty;
        var without = Tags().Replace(html, " ");
        return Spaces().Replace(WebUtility.HtmlDecode(without), " ").Trim();
    }

    private static string Capitalize(string value)
    {
        var clean = value.Trim();
        if (clean.Length == 0)
            return "Не определён";
        return char.ToUpper(clean[0]) + clean[1..];
    }

    private static Regex Word(string value) => new($@"(?<![{Letters}]){value}(?![{Letters}])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private const string Letters = "А-Яа-яЁёA-Za-z";

    [GeneratedRegex(@"контроль\s+за\s+исполнением[\s\S]{0,80}(?:возложить|возлагаю|оставляю)|(?:возложить|возлагаю|оставляю)[\s\S]{0,80}контроль\s+за\s+исполнением", RegexOptions.IgnoreCase)]
    private static partial Regex ControlClause();

    [GeneratedRegex(@"утративш\w*\s+силу", RegexOptions.IgnoreCase)]
    private static partial Regex Repealed();

    [GeneratedRegex(@"(?<=[.!?])\s+")]
    private static partial Regex Sentences();

    [GeneratedRegex(@"заявлен\w*", RegexOptions.IgnoreCase)]
    private static partial Regex Claimed();

    [GeneratedRegex(@"финансово-экономическ", RegexOptions.IgnoreCase)]
    private static partial Regex Feo();

    [GeneratedRegex(@" {2,}|\t+")]
    private static partial Regex DoubleSpace();

    [GeneratedRegex(@" +(?=[,.;:!?»])")]
    private static partial Regex SpaceBefore();

    [GeneratedRegex(@"(?<=[«(]) +")]
    private static partial Regex SpaceAfter();

    [GeneratedRegex(@"№(?!\s*\d)")]
    private static partial Regex NumberSign();

    [GeneratedRegex(@"(?<![А-Яа-яЁёA-Za-z.])(?:п|ст|ч)\.(?!\s*\d)", RegexOptions.IgnoreCase)]
    private static partial Regex ClauseSign();

    [GeneratedRegex(@"(?<![А-Яа-яЁёA-Za-z])приложени(?:е|я|ю|и)(?![А-Яа-яЁёA-Za-z])(?!\s+к\b|\s*№\s*\d|\s+\d)", RegexOptions.IgnoreCase)]
    private static partial Regex Annex();

    [GeneratedRegex(@"_{2,}")]
    private static partial Regex BlankSlot();

    [GeneratedRegex(@"https?://(?![\w.-]+\.[a-zа-я]{2,})\S*", RegexOptions.IgnoreCase)]
    private static partial Regex BrokenLink();

    [GeneratedRegex(@"\d{1,2}\s+(?:января|февраля|марта|апреля|мая|июня|июля|августа|сентября|октября|ноября|декабря)\s+(?:19\d{2}|200\d|201[0-4])|\d{1,2}\.\d{1,2}\.(?:19\d{2}|200\d|201[0-4])", RegexOptions.IgnoreCase)]
    private static partial Regex OldDate();

    [GeneratedRegex(@"(?<![А-Яа-яЁёA-Za-z])агенств", RegexOptions.IgnoreCase)]
    private static partial Regex Agency();

    [GeneratedRegex(@"в течении", RegexOptions.IgnoreCase)]
    private static partial Regex During();

    [GeneratedRegex(@"из за(?![А-Яа-яЁёA-Za-z])", RegexOptions.IgnoreCase)]
    private static partial Regex Because();

    [GeneratedRegex(@"(?<![А-Яа-яЁёA-Za-z])([А-Яа-яЁёA-Za-z]{3,})\s+\1(?![А-Яа-яЁёA-Za-z])", RegexOptions.IgnoreCase)]
    private static partial Regex Repeated();

    [GeneratedRegex(@"\d[\d\s]{0,15}(?:[.,]\d{1,2})?\s*(?:тыс\.?\s*|млн\.?\s*)?(?:руб(?:л[а-я]*)?|₽)", RegexOptions.IgnoreCase)]
    private static partial Regex Amount();

    [GeneratedRegex(@"приказ|распоряжение|постановление|служебн(?:ая|ой)\s+записк\w*", RegexOptions.IgnoreCase)]
    private static partial Regex DocType();

    [GeneratedRegex(@"\d{1,2}\.\d{1,2}\.\d{2,4}|\d{1,2}\s+(?:января|февраля|марта|апреля|мая|июня|июля|августа|сентября|октября|ноября|декабря)\s+\d{4}", RegexOptions.IgnoreCase)]
    private static partial Regex DateToken();

    [GeneratedRegex(@"бессрочно|срок(?:ом)?\s+до\s+\d{1,2}\.\d{1,2}\.\d{2,4}|срок(?:ом)?\s+до\s+[^\n.]{1,40}|до\s+\d{1,2}\.\d{1,2}\.\d{2,4}", RegexOptions.IgnoreCase)]
    private static partial Regex Validity();

    [GeneratedRegex(@"<[^>]+>")]
    private static partial Regex Tags();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    private sealed record Hit(int Order, int Start, int End, string Quote, string Kind, string? Suggestion, string Note);
}
