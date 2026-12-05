using System.Net;
using System.Text.RegularExpressions;
using Application.DTO;

namespace Application.Services.Drafts;

/// <summary>
/// Собирает бланк организационно-распорядительного документа по ГОСТ Р 7.0.97-2025.
/// Продольный бланк: герб, вид документа, орган, дата и номер, место, заголовок, текст с абзацным отступом.
/// Факты берутся только из сути. Внешняя модель не вызывается.
/// </summary>
public static partial class DraftExpand
{
    private const string Body = "text-align:justify;text-indent:47px;line-height:1.3;margin:0";

    /// <summary>
    /// Возвращает имя файла и HTML листа. Сохранённый черновик не меняет и не оценивает.
    /// </summary>
    public static DraftExpandDto Expand(string gist)
    {
        var text = Spaces().Replace(gist.Trim(), " ");
        var kind = KindOf(text);
        var points = Points(text, kind);
        var html = string.Concat(
            Block("text-align:center;margin:0", "<img src=\"/drafts/gerb.png\" alt=\"Герб\" width=\"76\" height=\"99\" style=\"display:block;width:76px;height:auto;margin:0 auto\">"),
            Block("text-align:center;margin:12px 0 0;font-size:21px;letter-spacing:0.16em;font-weight:700", WebUtility.HtmlEncode(kind.Heading)),
            Block("text-align:center;margin:4px 0 0;font-weight:700", WebUtility.HtmlEncode(Agency(text))),
            Block("text-align:center;margin:16px 0 0", $"от {Blank(34)} {Blank(118)} 20{Blank(32)} г.&nbsp;&nbsp;№ {Blank(64)}"),
            Block("text-align:center;margin:2px 0 0", $"г. {Blank(150)}"),
            Block("text-align:center;margin:18px 0 0;font-weight:700", WebUtility.HtmlEncode(Title(text))),
            Block(Body + ";margin-top:16px", WebUtility.HtmlEncode(Preamble(text))),
            Block(Body, WebUtility.HtmlEncode(kind.Command)),
            string.Concat(points.Select(item => Block(Body + ";margin-top:6px", WebUtility.HtmlEncode(item)))),
            Signature(Position(text)),
            Block("text-align:left;margin:20px 0 0;font-size:16px", $"Исп. {Blank(140)}, тел. {Blank(110)}"));
        html = Blanks().Replace(html, Blank(72));

        return new DraftExpandDto
        {
            FileName = kind.FileName,
            Html = html,
        };
    }

    private static string Agency(string text)
    {
        var named = Ministry().Match(text);
        return named.Success ? Capitalize(named.Value) : "Наименование органа исполнительной власти";
    }

    private static string Title(string text)
    {
        if (text.Contains("выдел", StringComparison.OrdinalIgnoreCase)
            && text.Contains("ремонт", StringComparison.OrdinalIgnoreCase)
            && Schools().IsMatch(text))
        {
            return "О выделении средств на ремонт образовательных организаций";
        }

        var rest = Verb().Replace(text, "", 1).Trim().TrimEnd('.', '!', '?', ' ');
        if (rest.Length == 0)
            rest = "исполнении поручения";
        if (rest.Length > 140)
            rest = rest[..140].Trim();
        var noun = NounOf(text);
        var title = noun.Length == 0 ? "О " + LowerFirst(rest) : "О " + noun + " " + LowerFirst(rest);
        return title.TrimEnd('.', ' ');
    }

    private static string Preamble(string text)
    {
        var basis = LegalBasis().Match(text);
        if (!basis.Success)
            return "В целях ___________ и в соответствии с ___________.";
        return Capitalize(basis.Value.Trim().TrimEnd('.')) + ".";
    }

    private static List<string> Points(string text, ActKind kind)
    {
        var items = Sentences(text);
        if (items.Count < 2)
            items.Add("Исполнителю ___________ обеспечить выполнение. Источник финансирования: ___________.");
        items.Add(Control(text, kind));
        return items.Select((item, index) => $"{index + 1}. {item}").ToList();
    }

    private static List<string> Sentences(string text)
    {
        var parts = SentenceSplit().Split(text).Select(item => item.Trim()).Where(item => item.Length > 0).Take(6).ToList();
        if (parts.Count == 0)
            parts.Add(text);
        return parts.Select(item => Capitalize(item.TrimEnd('.', '!', '?')) + ".").ToList();
    }

    private static string Control(string text, ActKind kind)
    {
        var who = NamedController().Match(text);
        var pronoun = kind.ControlObject.StartsWith("служеб", StringComparison.Ordinal) ? "настоящей" : "настоящего";
        if (who.Success)
            return $"Контроль за исполнением {pronoun} {kind.ControlObject} возложить на {who.Groups[1].Value.Trim().TrimEnd('.')}.";
        return $"Контроль за исполнением {pronoun} {kind.ControlObject} оставляю за собой.";
    }

    private static string Position(string text)
    {
        var role = Role().Match(text);
        return role.Success ? Capitalize(role.Value) : "Министр";
    }

    private static ActKind KindOf(string text)
    {
        if (Note().IsMatch(text))
            return new ActKind("СЛУЖЕБНАЯ ЗАПИСКА", "Служебная записка.docx", "служебной записки", "прошу:");
        if (text.Contains("постановлен", StringComparison.OrdinalIgnoreCase))
            return new ActKind("ПОСТАНОВЛЕНИЕ", "Проект постановления.docx", "постановления", "постановляю:");
        if (text.Contains("распоряжен", StringComparison.OrdinalIgnoreCase))
            return new ActKind("РАСПОРЯЖЕНИЕ", "Проект распоряжения.docx", "распоряжения", "обязываю:");
        if (text.Contains("прошу", StringComparison.OrdinalIgnoreCase)
            && !text.Contains("приказ", StringComparison.OrdinalIgnoreCase)
            && !OrderVerb().IsMatch(text))
            return new ActKind("СЛУЖЕБНАЯ ЗАПИСКА", "Служебная записка.docx", "служебной записки", "прошу:");
        return new ActKind("ПРИКАЗ", "Проект приказа.docx", "приказа", "приказываю:");
    }

    private static string NounOf(string text)
    {
        if (text.Contains("выдел", StringComparison.OrdinalIgnoreCase))
            return "выделении";
        if (text.Contains("поруч", StringComparison.OrdinalIgnoreCase))
            return "поручении";
        if (text.Contains("утверд", StringComparison.OrdinalIgnoreCase))
            return "утверждении";
        if (text.Contains("отмен", StringComparison.OrdinalIgnoreCase))
            return "отмене";
        return "";
    }

    private static string Block(string style, string inner) => $"<p style=\"{style}\">{inner}</p>";

    private static string Blank(int width) =>
        $"<span style=\"display:inline-block;width:{width}px;height:0.95em;border-bottom:1px solid #0b1f33;vertical-align:bottom\"></span>";

    private static string Signature(string position) =>
        "<table class=\"sign\" style=\"width:100%;border-collapse:collapse;margin-top:28px\"><tr>" +
        $"<td style=\"border:none;padding:0;width:46%;vertical-align:bottom\">{WebUtility.HtmlEncode(position)}</td>" +
        $"<td style=\"border:none;padding:0;width:24%;text-align:center;vertical-align:bottom\">{Blank(120)}</td>" +
        $"<td style=\"border:none;padding:0;width:30%;text-align:right;vertical-align:bottom\">{Blank(140)}</td>" +
        "</tr></table>";

    private static string Capitalize(string value)
    {
        var clean = value.Trim();
        if (clean.Length == 0)
            return clean;
        return char.ToUpper(clean[0]) + clean[1..];
    }

    private static string LowerFirst(string value)
    {
        var clean = value.Trim();
        if (clean.Length == 0)
            return clean;
        return char.ToLower(clean[0]) + clean[1..];
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    [GeneratedRegex(@"_{2,}")]
    private static partial Regex Blanks();

    [GeneratedRegex(@"министерств\w*(?:\s+[а-яё]+){1,4}", RegexOptions.IgnoreCase)]
    private static partial Regex Ministry();

    [GeneratedRegex(@"школ", RegexOptions.IgnoreCase)]
    private static partial Regex Schools();

    [GeneratedRegex(@"^\s*(?:выделить|поручить|утвердить|обязать|ввести|отменить|направить|обеспечить)\s+", RegexOptions.IgnoreCase)]
    private static partial Regex Verb();

    [GeneratedRegex(@"выделить|поручить|утвердить|обязать|ввести|отменить|направить|обеспечить", RegexOptions.IgnoreCase)]
    private static partial Regex OrderVerb();

    [GeneratedRegex(@"(?<=[.!?])\s+")]
    private static partial Regex SentenceSplit();

    [GeneratedRegex(@"на основании[^.]{3,160}", RegexOptions.IgnoreCase)]
    private static partial Regex LegalBasis();

    [GeneratedRegex(@"возложить\s+на\s+([^.]{2,80})", RegexOptions.IgnoreCase)]
    private static partial Regex NamedController();

    [GeneratedRegex(@"(?<![А-Яа-яЁё])(?:министр|министра|министру|министром|министре|губернатор\w*|директор\w*|начальник\w*)(?![А-Яа-яЁё])", RegexOptions.IgnoreCase)]
    private static partial Regex Role();

    [GeneratedRegex(@"служебн\w*\s+записк", RegexOptions.IgnoreCase)]
    private static partial Regex Note();

    private sealed record ActKind(string Heading, string FileName, string ControlObject, string Command);
}
