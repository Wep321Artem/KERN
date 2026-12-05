import argparse
import json
import re
import time
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

import pymupdf

from marker_api import publish_markers


def _spaced_pattern(forms):
    alternatives = (
        r"\s*".join(re.escape(letter) for letter in form)
        for form in forms
    )
    return re.compile(r"\b(?:" + "|".join(alternatives) + r")\b", re.IGNORECASE)


ACT_TYPES = (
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
DOCUMENT_NUMBER_PATTERN = re.compile(
    r"(?:№|No\.?)\s*([0-9][0-9A-Za-zА-Яа-яЁё/-]*)", re.IGNORECASE
)
YEAR_PATTERN = re.compile(r"\b((?:19|20)\d{2})\b")
CONTROL_PATTERN = re.compile(r"контроль\s+за\s+исполнением", re.IGNORECASE)


def extract_metadata(first_page_text, document_text):
    header = "\n".join(first_page_text.splitlines()[:30])
    act_type = next(
        (name for name, pattern in ACT_TYPES if pattern.search(header)),
        None,
    )
    number = DOCUMENT_NUMBER_PATTERN.search(header)
    year = YEAR_PATTERN.search(header)
    authority = next(
        (
            line.strip()
            for line in header.splitlines()[:15]
            if line.strip() and AUTHORITY_PATTERN.match(line.strip())
        ),
        None,
    )
    return {
        "act_type": act_type,
        "doc_num": number.group(1) if number else None,
        "year": int(year.group(1)) if year else None,
        "authority": authority,
        "has_control": bool(CONTROL_PATTERN.search(document_text)),
    }


def parse_document(job):
    root, name = job
    rows = []
    try:
        with pymupdf.open(root / name) as doc:
            page_texts = [page.get_text() for page in doc]
            first_page = page_texts[0] if page_texts else ""
            metadata = extract_metadata(first_page, "\n".join(page_texts))
            for page in doc:
                for block in page.get_text("blocks"):
                    text = " ".join(block[4].split())
                    if block[6] == 0 and text:
                        rows.append(
                            (
                                name,
                                page.number + 1,
                                json.dumps(block[:4]),
                                metadata["year"],
                                metadata["doc_num"],
                                text,
                            )
                        )
            return name, len(doc), metadata, rows, ""
    except Exception as exc:
        return name, 0, {}, [], f"{type(exc).__name__}: {exc}"


def _marker(name, pages, metadata, rows):
    opening = " ".join(row[5] for row in rows[:3])[:1000] or None
    return {
        "fileName": name,
        "pdfPageCount": pages,
        "readingMethod": "Текст PDF" if rows else "Скан без текста",
        "actType": metadata.get("act_type"),
        "headerAuthority": metadata.get("authority"),
        "openingLines": opening,
        "headerCheckNote": None if rows else "Нет текстового слоя, шапку нужно сверить.",
    }


def parse(job):
    name, pages, _, rows, error = parse_document(job)
    return name, pages, rows, error


def ingest(root, limit=None, workers=4):
    root = Path(root)
    files = sorted(
        path.relative_to(root).as_posix()
        for path in root.rglob("*")
        if path.is_file() and path.suffix.lower() == ".pdf"
    )
    if limit:
        files = files[:limit]
    if not files:
        raise SystemExit("PDF не найдены")
    if workers < 1:
        raise ValueError("Число workers должно быть положительным")

    start = time.monotonic()
    markers = []
    errors = []
    with ProcessPoolExecutor(max_workers=workers) as pool:
        for name, pages, metadata, rows, error in pool.map(
            parse_document, ((root, file) for file in files), chunksize=4
        ):
            if error:
                errors.append((name, error))
            markers.append(_marker(name, pages, metadata, rows))
    saved = publish_markers(markers)
    print(
        f"Файлов: {len(files)}, с ошибкой чтения: {len(errors)}, карточек в DocumentMarkers: {saved},",
        round(time.monotonic() - start, 2),
        "seconds",
        flush=True,
    )
    for name, error in errors:
        print(f"Не удалось обработать {name}: {error}", flush=True)
    return saved


if __name__ == "__main__":
    cli = argparse.ArgumentParser()
    cli.add_argument("folder", type=Path)
    cli.add_argument("--limit", type=int)
    cli.add_argument("--workers", type=int, default=4)
    args = cli.parse_args()
    ingest(args.folder, args.limit, args.workers)
