import json
import math
import re
import sys
from collections import Counter, defaultdict
from concurrent.futures import ThreadPoolExecutor, as_completed
from pathlib import Path

import numpy as np
import pymupdf

ROOT = Path(__file__).resolve().parent
INDEX = ROOT / "search_index"
PASSAGES = INDEX / "passages.jsonl"
VECTORS = INDEX / "vectors.npy"
MODEL_CANDIDATES = (
    Path.home() / "models" / "multilingual-e5-small",
    Path(r"D:\AI\models--MintplexLabs--multilingual-e5-small\snapshots\4fd851a90ba06323d9428739c08ff91b09a1bfbe"),
)
TOKENIZER_BYTES = 17082730
ONNX_BYTES = 470268510
TOKEN = re.compile(r"[0-9A-Za-zА-Яа-яЁё]+")

_bundle = None
_encoder = None


def ready():
    return PASSAGES.exists() and VECTORS.exists()


def _model_files():
    for folder in MODEL_CANDIDATES:
        tokenizer = folder / "tokenizer.json"
        weights = folder / "onnx" / "model_quantized.onnx"
        if (
            tokenizer.is_file()
            and weights.is_file()
            and tokenizer.stat().st_size == TOKENIZER_BYTES
            and weights.stat().st_size == ONNX_BYTES
        ):
            return tokenizer, weights
    folder = MODEL_CANDIDATES[0]
    raise FileNotFoundError(
        "Модель multilingual-e5-small не скачана целиком. Нужны "
        f"{folder / 'tokenizer.json'} ({TOKENIZER_BYTES} байт) и "
        f"{folder / 'onnx' / 'model_quantized.onnx'} ({ONNX_BYTES} байт)."
    )


def _tokens(text):
    return [token.casefold() for token in TOKEN.findall(text)]


def _embedder():
    global _encoder
    if _encoder is not None:
        return _encoder
    import onnxruntime as ort
    from tokenizers import Tokenizer

    tokenizer_path, onnx_path = _model_files()
    tokenizer = Tokenizer.from_file(str(tokenizer_path))
    pad_id = tokenizer.token_to_id("<pad>") or 1
    tokenizer.enable_truncation(max_length=256)
    tokenizer.enable_padding(pad_id=pad_id, pad_token="<pad>")
    session = ort.InferenceSession(
        str(onnx_path),
        providers=["CPUExecutionProvider"],
    )
    _encoder = (tokenizer, session)
    return _encoder


def _vectors(tokenizer, session, texts, prefix):
    encoded = tokenizer.encode_batch([prefix + text for text in texts])
    input_ids = np.asarray([item.ids for item in encoded], dtype=np.int64)
    mask = np.asarray([item.attention_mask for item in encoded], dtype=np.int64)
    types = np.zeros_like(input_ids)
    hidden = session.run(
        ["last_hidden_state"],
        {"input_ids": input_ids, "attention_mask": mask, "token_type_ids": types},
    )[0]
    weights = mask[..., None].astype(np.float32)
    pooled = (hidden * weights).sum(axis=1) / np.maximum(weights.sum(axis=1), 1)
    norms = np.linalg.norm(pooled, axis=1, keepdims=True)
    return pooled / np.maximum(norms, 1e-12)


def _join(left, right):
    if left.endswith("-") and right[:1].islower():
        return left[:-1] + right
    return f"{left} {right}".strip()


def _union(left, right):
    return (
        min(left[0], right[0]),
        min(left[1], right[1]),
        max(left[2], right[2]),
        max(left[3], right[3]),
    )


def _paragraphs(lines):
    """Абзац — большой промежуток или строка с отступом вправо. Короткая шапка клеится к следующему абзацу."""
    if not lines:
        return []
    heights = sorted(box[3] - box[1] for _, box in lines)
    height = heights[len(heights) // 2] or 1
    groups = [[lines[0]]]
    for text, box in lines[1:]:
        _, previous = groups[-1][-1]
        gap = box[1] - previous[3]
        indent = box[0] - previous[0]
        if gap > height * 0.65 or (indent > height * 0.8 and gap > height * 0.15):
            groups.append([(text, box)])
        else:
            groups[-1].append((text, box))
    items = []
    for group in groups:
        text = ""
        box = group[0][1]
        for line, line_box in group:
            text = _join(text, line) if text else line
            box = _union(box, line_box)
        items.append((text, box))
    folded = []
    bucket = None
    for text, box in items:
        if bucket is None:
            bucket = (text, box)
            continue
        if len(bucket[0]) < 40:
            bucket = (_join(bucket[0], text), _union(bucket[1], box))
        else:
            folded.append(bucket)
            bucket = (text, box)
    if bucket is None:
        return []
    if folded and len(bucket[0]) < 40:
        previous = folded[-1]
        folded[-1] = (_join(previous[0], bucket[0]), _union(previous[1], bucket[1]))
    else:
        folded.append(bucket)
    return [(text, box) for text, box in folded if len(text) >= 40]


def _pdf_box(box, image_size, rect):
    width, height = image_size
    x0, y0, x1, y1 = box
    return [
        round(rect.x0 + x0 / width * rect.width, 1),
        round(rect.y0 + y0 / height * rect.height, 1),
        round(rect.x0 + x1 / width * rect.width, 1),
        round(rect.y0 + y1 / height * rect.height, 1),
    ]


def _text_rows(page, file_name):
    rows = []
    for block in page.get_text("blocks"):
        if block[6] != 0:
            continue
        text = " ".join(block[4].split())
        if len(text) < 40:
            continue
        rows.append({
            "file": file_name,
            "page": page.number + 1,
            "bbox": [round(value, 1) for value in block[:4]],
            "text": text[:1200],
        })
    return rows


def _ocr_rows(page, file_name):
    """Скан без текстового слоя: картинка страницы, слова Windows OCR, абзацы по координатам."""
    import winocr
    from PIL import Image

    pixmap = page.get_pixmap(matrix=pymupdf.Matrix(1.5, 1.5), alpha=False)
    image = Image.frombytes("RGB", (pixmap.width, pixmap.height), pixmap.samples)
    if max(image.size) > 4000:
        ratio = 4000 / max(image.size)
        image = image.resize((int(image.width * ratio), int(image.height * ratio)))
    recognized = winocr.recognize_pil_sync(image.convert("RGBA"), "ru")
    lines = []
    for line in recognized.get("lines") or []:
        words = [
            word for word in line.get("words") or []
            if word.get("text") and word.get("bounding_rect")
        ]
        if not words:
            continue
        rects = [word["bounding_rect"] for word in words]
        box = (
            min(item["x"] for item in rects),
            min(item["y"] for item in rects),
            max(item["x"] + item["width"] for item in rects),
            max(item["y"] + item["height"] for item in rects),
        )
        text = " ".join((line.get("text") or "").split())
        if text:
            lines.append((text, box))
    lines.sort(key=lambda item: (item[1][1], item[1][0]))
    return [
        {
            "file": file_name,
            "page": page.number + 1,
            "bbox": _pdf_box(box, image.size, page.rect),
            "text": text[:1200],
        }
        for text, box in _paragraphs(lines)
    ]


def _ocr_job(job):
    path, page_index, file_name = job
    try:
        with pymupdf.open(path) as document:
            return _ocr_rows(document[page_index], file_name)
    except Exception:
        return []


def _passages(root):
    """Первые три страницы скана. Дальше обычно приложения, а Windows OCR почти не параллелится."""
    rows = []
    jobs = []
    for path in sorted(root.rglob("*.pdf")):
        try:
            with pymupdf.open(path) as document:
                for page in document:
                    page_rows = _text_rows(page, path.name)
                    if page_rows or not page.get_images():
                        rows.extend(page_rows)
                        continue
                    if page.number < 3:
                        jobs.append((str(path), page.number, path.name))
        except Exception:
            continue
    if not jobs:
        return rows
    print(f"Распознавание {len(jobs)} страниц", flush=True)
    done = 0
    with ThreadPoolExecutor(max_workers=6) as pool:
        pending = [pool.submit(_ocr_job, job) for job in jobs]
        for future in as_completed(pending):
            rows.extend(future.result())
            done += 1
            if done % 200 == 0 or done == len(jobs):
                print(f"Готово страниц: {done}/{len(jobs)}", flush=True)
    return rows


def build(folder):
    """Читает PDF, сканы распознаёт, и строит гибридный индекс. Видеокарта не используется."""
    folder = Path(folder)
    rows = _passages(folder)
    if not rows:
        raise SystemExit("В папке нет текстовых фрагментов PDF")
    tokenizer, session = _embedder()
    parts = []
    for start in range(0, len(rows), 32):
        chunk = [row["text"] for row in rows[start:start + 32]]
        parts.append(_vectors(tokenizer, session, chunk, "passage: "))
        if start % 640 == 0 or start + 32 >= len(rows):
            print(f"Векторы: {min(start + 32, len(rows))}/{len(rows)}", flush=True)
    INDEX.mkdir(exist_ok=True)
    PASSAGES.write_text("\n".join(json.dumps(row, ensure_ascii=False) for row in rows), encoding="utf-8")
    np.save(VECTORS, np.vstack(parts).astype(np.float32))
    global _bundle
    _bundle = None
    return len(rows)


def _load():
    global _bundle
    if _bundle is not None:
        return _bundle
    if not ready():
        _bundle = None
        return None
    rows = [json.loads(line) for line in PASSAGES.read_text(encoding="utf-8").splitlines() if line]
    counts = []
    df = Counter()
    postings = defaultdict(list)
    for number, row in enumerate(rows):
        counts.append(Counter(_tokens(row["text"])))
        for term in counts[-1]:
            df[term] += 1
            postings[term].append(number)
    documents = len(rows)
    average = sum(sum(count.values()) for count in counts) / documents
    idf = {
        term: math.log(1 + (documents - freq + 0.5) / (freq + 0.5))
        for term, freq in df.items()
    }
    _bundle = {
        "rows": rows,
        "counts": counts,
        "postings": postings,
        "idf": idf,
        "average": average,
        "vectors": np.load(VECTORS),
    }
    return _bundle


def _bm25(bundle, query, limit):
    terms = _tokens(query)
    scores = defaultdict(float)
    for term in terms:
        weight = bundle["idf"].get(term)
        if not weight:
            continue
        for number in bundle["postings"].get(term, []):
            frequency = bundle["counts"][number][term]
            length = sum(bundle["counts"][number].values())
            denom = frequency + 1.5 * (1 - 0.75 + 0.75 * length / bundle["average"])
            scores[number] += weight * frequency * 2.5 / denom
    return [number for number, _ in sorted(scores.items(), key=lambda item: item[1], reverse=True)[:limit]]


def _dense(bundle, query, limit):
    tokenizer, session = _embedder()
    vector = _vectors(tokenizer, session, [query], "query: ")[0]
    scores = bundle["vectors"] @ vector
    return [int(number) for number in np.argsort(scores)[::-1][:limit]]


def search(query, count):
    """Топ фрагментов: BM25 по номерам и датам плюс e5-small по смыслу, всё на процессоре."""
    bundle = _load()
    if not bundle or not query.strip() or count < 1:
        return []
    pool = max(count * 4, 20)
    fused = defaultdict(float)
    for rank, number in enumerate(_bm25(bundle, query, pool)):
        fused[number] += 1 / (60 + rank)
    try:
        dense = _dense(bundle, query, pool)
    except Exception:
        dense = []
    for rank, number in enumerate(dense):
        fused[number] += 1 / (60 + rank)
    chosen = sorted(fused, key=fused.get, reverse=True)[:count]
    return [
        dict(
            file=bundle["rows"][number]["file"],
            page=bundle["rows"][number]["page"],
            text=bundle["rows"][number]["text"],
            bbox=bundle["rows"][number]["bbox"],
        )
        for number in chosen
    ]


if __name__ == "__main__":
    import sys

    folder = Path(sys.argv[1]) if len(sys.argv) > 1 else ROOT / "demo_sources"
    print(build(folder))
