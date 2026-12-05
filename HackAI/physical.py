import re
from io import BytesIO

import pymupdf

CM = 72 / 2.54
FEO = re.compile(r"\bФЭО\b|финансово[-– ]экономическ\w*\s+обоснован\w*", re.IGNORECASE)


def _issue(key, severity, description, quote, fix, page=None, bbox=None):
    item = dict(
        id=key,
        type=severity,
        category="Нормоконтроль",
        description=description,
        bad_quote=quote,
        suggested_fix=fix,
        quick_fix=fix,
    )
    if page is not None:
        item["page"] = page
    if bbox is not None:
        item["bbox"] = [round(value, 1) for value in bbox]
    return item


def inspect_pdf(source, attached):
    """Проверяет PDF без нейросети: пробелы, шрифт, поля и наличие файла ФЭО."""
    issues = []
    pages = []
    data = source if isinstance(source, (bytes, bytearray)) else source.read()
    with pymupdf.open(stream=BytesIO(data), filetype="pdf") as document:
        spans = []
        for page in document:
            found = False
            for block in page.get_text("dict")["blocks"]:
                if block.get("type") != 0:
                    continue
                for line in block.get("lines", []):
                    for span in line.get("spans", []):
                        text = span.get("text") or ""
                        if not text.strip():
                            continue
                        found = True
                        spans.append((page.number + 1, page.rect, span, text))
            if not found:
                pages.append("")

        if not spans:
            issues.append(_issue(
                "scan_unreadable",
                "warning",
                "Нет текстового слоя, шрифт и поля нужно сверить",
                "",
                "Нужен PDF с текстовым слоем",
            ))
            return "", issues

        chunks = []
        seen_space = seen_font = False
        body = []
        for page_no, rect, span, text in spans:
            chunks.append(text)
            bbox = span["bbox"]
            if not seen_space and re.search(r" {2,}", text):
                seen_space = True
                issues.append(_issue(
                    "double_spaces",
                    "critical",
                    "В тексте обнаружены двойные пробелы",
                    text.strip(),
                    re.sub(r" {2,}", " ", text).strip(),
                    page_no,
                    bbox,
                ))
            font = (span.get("font") or "").casefold()
            size = float(span.get("size") or 0)
            if not seen_font and ("times" not in font or abs(size - 14) > 0.6):
                seen_font = True
                issues.append(_issue(
                    "font_mismatch",
                    "warning",
                    "Требуется Times New Roman 14 пт",
                    text.strip()[:180],
                    "Применить Times New Roman 14 пт",
                    page_no,
                    bbox,
                ))
            if bbox[1] > rect.y0 + 1.2 * CM and bbox[3] < rect.y1 - 1.2 * CM:
                body.append((page_no, rect, bbox, text))

        if body:
            page_no, rect, bbox, text = min(body, key=lambda item: item[2][0] - item[1].x0)
            left = (bbox[0] - rect.x0) / CM
            if left < 2.5:
                issues.append(_issue(
                    "left_margin",
                    "critical",
                    f"Некорректное левое поле: {left:.1f} см",
                    f"Левое поле: {left:.1f} см",
                    "Установить левое поле не менее 2,5 см",
                    page_no,
                    bbox,
                ))
            page_no, rect, bbox, text = max(body, key=lambda item: item[1].x1 - item[2][2])
            right = (rect.x1 - bbox[2]) / CM
            if right < 1:
                issues.append(_issue(
                    "right_margin",
                    "critical",
                    f"Некорректное правое поле: {right:.1f} см",
                    f"Правое поле: {right:.1f} см",
                    "Установить правое поле не менее 1 см",
                    page_no,
                    bbox,
                ))

        text_all = "\n".join(chunks)
        feo = FEO.search(text_all)
        if feo and not any(re.search(r"фэо|feo|финансово[- ]экономическ", name, re.IGNORECASE) for name in attached):
            issues.append(_issue(
                "missing_feo",
                "critical",
                "Отсутствует приложение ФЭО",
                feo.group(0),
                "REQUEST_FILE_UPLOAD:feo",
            ))
        return text_all, issues
