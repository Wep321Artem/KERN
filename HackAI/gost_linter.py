import re

from docx import Document
from docx.oxml.ns import qn
from docx.text.paragraph import Paragraph


def _spaced_pattern(forms):
    alternatives = (
        r"\s*".join(re.escape(letter) for letter in form)
        for form in forms
    )
    return re.compile(r"\b(?:" + "|".join(alternatives) + r")\b", re.IGNORECASE)


ACT_TYPE_PATTERNS = (
    ("Постановление", _spaced_pattern(("постановление", "постановления"))),
    ("Распоряжение", _spaced_pattern(("распоряжение", "распоряжения"))),
    ("Приказ", _spaced_pattern(("приказ", "приказа", "приказом", "приказы"))),
)
AUTHORITY_PATTERN = _spaced_pattern(
    (
        "правительство", "правительства", "администрация", "администрации",
        "министерство", "министерства", "комитет", "комитета",
        "департамент", "департамента", "управление", "управления",
        "губернатор", "губернатора", "совет", "совета",
    )
)


def _compact(value):
    return "".join(value.casefold().split())


def _act_type(text):
    return next(
        (name for name, pattern in ACT_TYPE_PATTERNS if pattern.search(text)),
        None,
    )


def _authority(text):
    for line in text.splitlines()[:15]:
        if line.strip() and AUTHORITY_PATTERN.match(line.strip()):
            return line.strip()
    match = AUTHORITY_PATTERN.search(text)
    if match:
        return text[match.start():match.start() + 120].split("«", 1)[0].strip()
    return None


def reference_templates():
    return {
        "authority": None,
        "act_types": ["Постановление", "Распоряжение", "Приказ"],
    }


def lint(stream, attached, reference=None):
    doc = Document(stream)
    issues = []

    def issue(key, severity, description, quote, fix):
        issues.append(
            dict(
                id=key,
                type=severity,
                category="Нормоконтроль",
                description=description,
                bad_quote=quote,
                suggested_fix=fix,
                quick_fix=fix,
            )
        )

    paragraphs = [Paragraph(p, doc) for p in doc.element.body.iter(qn("w:p"))]
    text = "\n".join(p.text for p in paragraphs)
    nonempty_paragraphs = [p.text.strip() for p in paragraphs if p.text.strip()]

    for paragraph in paragraphs:
        if re.search(r" {2,}", paragraph.text):
            issue(
                "double_spaces",
                "critical",
                "В тексте обнаружены двойные пробелы",
                paragraph.text,
                re.sub(r" {2,}", " ", paragraph.text),
            )
            break

    repeated_word = re.search(
        r"\b([а-яё]{2,})(?:\s+\1\b)+", text, re.IGNORECASE
    )
    if repeated_word:
        quote = repeated_word.group(0)
        issue(
            "repeated_word",
            "warning",
            "Возможно, слово случайно повторено",
            quote,
            re.sub(r"(?:\s+[а-яё]+)+$", "", quote, flags=re.IGNORECASE),
        )

    spaced_word = re.search(r"\b(?:[а-яё]\s+){3,}[а-яё]\b", text, re.IGNORECASE)
    if spaced_word:
        quote = spaced_word.group(0)
        issue(
            "split_word",
            "warning",
            "Возможно, слово разбито лишними пробелами",
            quote,
            re.sub(r"\s+", "", quote),
        )

    repeated_letter = re.search(r"([а-яё])\1{2,}", text, re.IGNORECASE)
    if repeated_letter:
        quote = repeated_letter.group(0)
        issue(
            "repeated_letter",
            "warning",
            "Возможно, в слове случайно повторена буква",
            quote,
            re.sub(r"([а-яё])\1{2,}", r"\1\1", quote, flags=re.IGNORECASE),
        )

    punctuation_spacing = re.search(r"\s+[,.!?;:]", text)
    if punctuation_spacing:
        quote = punctuation_spacing.group(0)
        issue(
            "punctuation_spacing",
            "warning",
            "Перед знаком препинания обнаружен лишний пробел",
            quote,
            re.sub(r"\s+", "", quote),
        )

    defaults = doc.styles.element.find(".//" + qn("w:rPrDefault"))
    default_size = defaults.find(".//" + qn("w:sz")) if defaults is not None else None
    default_fonts = defaults.find(".//" + qn("w:rFonts")) if defaults is not None else None
    for paragraph in paragraphs:
        for run in paragraph.runs:
            if not run.text.strip():
                continue
            fonts = [run.font]
            for style in (run.style, paragraph.style):
                while style is not None:
                    fonts.append(style.font)
                    style = style.base_style
            face = next(
                (
                    font.name
                    for font in fonts
                    if font.name
                ),
                default_fonts.get(qn("w:ascii")) if default_fonts is not None else None,
            )
            size = next(
                (font.size.pt for font in fonts if font.size),
                int(default_size.get(qn("w:val"))) / 2 if default_size is not None else None,
            )
            if face != "Times New Roman" or size != 14:
                issue(
                    "font_mismatch",
                    "warning",
                    "Требуется Times New Roman 14 пт",
                    run.text,
                    "Применить Times New Roman 14 пт",
                )
                break
        else:
            continue
        break

    margin_rules = (
        ("left_margin", "левое", "left_margin", 2.5, 5.0, "не менее 2,5 см"),
        ("right_margin", "правое", "right_margin", 1.0, 5.0, "не менее 1 см"),
        ("top_margin", "верхнее", "top_margin", 1.5, 5.0, "от 1,5 до 5 см"),
        ("bottom_margin", "нижнее", "bottom_margin", 1.5, 5.0, "от 1,5 до 5 см"),
    )
    for section in doc.sections:
        for key, label, attribute, minimum, maximum, expected in margin_rules:
            value = getattr(section, attribute)
            if value is None:
                continue
            centimeters = value.cm
            if centimeters < minimum or centimeters > maximum:
                issue(
                    key,
                    "critical",
                    f"Некорректное {label} поле: {centimeters:.1f} см",
                    f"{label.capitalize()} поле: {centimeters:.1f} см",
                    f"Установить {label} поле {expected}",
                )

    header = "\n".join(nonempty_paragraphs[:12])
    references = reference or {}
    expected_authority = references.get("authority")
    if expected_authority and _compact(expected_authority) not in _compact(header):
        observed_authority = _authority(header) or (nonempty_paragraphs[0] if nonempty_paragraphs else "")
        issue(
            "missing_authority",
            "critical",
            f"В шапке отсутствует эталонное наименование органа: {expected_authority}",
            observed_authority,
            expected_authority,
        )

    expected_types = references.get("act_types") or []
    actual_type = _act_type(header)
    if not actual_type:
        issue(
            "missing_act_type",
            "critical",
            "В шапке не указан вид правового акта",
            header[:300],
            expected_types[0] if expected_types else "Указать вид акта: постановление, распоряжение или приказ",
        )
    elif expected_types and actual_type not in expected_types:
        issue(
            "unexpected_act_type",
            "critical",
            f"Вид акта «{actual_type}» отсутствует в эталонных шаблонах",
            actual_type,
            expected_types[0],
        )

    feo = re.search(
        r"\bФЭО\b|финансово[-– ]экономическ\w*\s+обоснован\w*",
        text,
        re.IGNORECASE,
    )
    if feo and not any(
        re.search(r"фэо|feo|финансово[- ]экономическ", filename, re.IGNORECASE)
        for filename in attached
    ):
        issue(
            "missing_feo",
            "critical",
            "Отсутствует приложение ФЭО",
            feo.group(0),
            "REQUEST_FILE_UPLOAD:feo",
        )

    final_paragraph = nonempty_paragraphs[-1] if nonempty_paragraphs else ""
    if not re.search(r"контроль\s+за\s+исполнением", final_paragraph, re.IGNORECASE):
        genitive_act_type = {
            "Постановление": "постановления",
            "Распоряжение": "распоряжения",
            "Приказ": "приказа",
        }
        act_instrument = genitive_act_type.get(actual_type, "акта")
        issue(
            "missing_control_clause",
            "critical",
            "В заключительном пункте отсутствует поручение о контроле за исполнением",
            final_paragraph,
            f"Контроль за исполнением настоящего {act_instrument} оставляю за собой.",
        )

    return text, issues
