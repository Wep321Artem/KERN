import json
import os
import re
from collections import defaultdict
from pathlib import Path
from urllib.request import Request, urlopen

ROOT = Path(__file__).resolve().parent
PASSAGES = ROOT / "search_index" / "passages.jsonl"
OUT = ROOT / "analytics_out" / "acts.json"
OLLAMA = os.environ.get("OLLAMA_URL", "http://127.0.0.1:11434")

TOPICS = ("ЖКХ", "образование", "кадры", "бюджет", "имущество", "иное")
KINDS = ("provision", "assignment", "measure_introduced", "measure_cancelled")
AUDIENCES = ("ministry", "municipality", "organization")
REPEALS = ("none", "full", "partial")
MONTHS = {
    "января": 1, "февраля": 2, "марта": 3, "апреля": 4, "мая": 5, "июня": 6,
    "июля": 7, "августа": 8, "сентября": 9, "октября": 10, "ноября": 11, "декабря": 12,
}
DATE_PATTERN = re.compile(
    r"(\d{1,2})\s+(января|февраля|марта|апреля|мая|июня|июля|августа|сентября|октября|ноября|декабря)\s+(\d{4})",
    re.IGNORECASE,
)
NUMBER_PATTERN = re.compile(r"(?:№|N2|No\.?)\s*([0-9][0-9A-Za-zА-Яа-яЁё/-]*)", re.IGNORECASE)
AMOUNT_PATTERN = re.compile(
    r"(\d[\d\s]{0,12}\d|\d)\s*(?:тыс\.?\s*)?(руб(?:лей|ля|\.)?)",
    re.IGNORECASE,
)
ACT_TYPES = (
    ("Постановление", ("постановление", "постановления")),
    ("Распоряжение", ("распоряжение", "распоряжения")),
    ("Приказ", ("приказ", "приказа")),
)
TASK = (
    "Разбери один акт Калининградской области. Верни JSON. "
    "Бери только то, что прямо есть в тексте. Цитаты копируй дословно. "
    "Поля: act_type, date (ГГГГ-ММ-ДД или пусто), number, place, signer_name, signer_position, "
    "effective_text, has_basis, repeal_kind (none, full или partial), has_cofinancing, "
    "topic (одно из: ЖКХ, образование, кадры, бюджет, имущество, иное), "
    "operative (список объектов kind и text; kind: provision, assignment, measure_introduced, measure_cancelled), "
    "amounts (список value, currency, purpose), "
    "funding (список source и share; share число или null), "
    "addressees (список name, audience, is_group; audience: ministry, municipality, organization). "
    "Несколько сумм не означают софинансирование. Нет фразы об утрате силы — repeal_kind равен none."
)


def _fold(text):
    return "".join(text.casefold().split())


def _load():
    grouped = defaultdict(list)
    for line in PASSAGES.read_text(encoding="utf-8").splitlines():
        if not line:
            continue
        row = json.loads(line)
        grouped[row["file"]].append(row)
    return grouped


def _document(rows):
    ordered = sorted(rows, key=lambda row: (row["page"], row.get("bbox", [0, 0])[1]))
    return "\n".join(row["text"] for row in ordered)


def _view(text):
    head = text[:2500]
    folded = text.casefold()
    for word in ("постановляет", "приказывает", "распоряжается"):
        place = folded.find(word)
        if place == -1:
            continue
        tail = text[max(0, place - 200):place + 1800]
        if tail not in head:
            return head + "\n" + tail
    return text[:4000]


def _act_type(text):
    head = text[:800].casefold()
    for name, forms in ACT_TYPES:
        if any(form in head for form in forms):
            return name
    return ""


def _rules(text):
    date = DATE_PATTERN.search(text)
    number = NUMBER_PATTERN.search(text[:1200])
    repeal = "none"
    folded = text.casefold()
    if "утрат" in folded and "сил" in folded:
        repeal = "full" if "полностью" in folded or "в целом" in folded else "partial"
    amounts = []
    for match in AMOUNT_PATTERN.finditer(text):
        digits = re.sub(r"\D", "", match.group(1))
        if not digits:
            continue
        amounts.append({
            "value": int(digits),
            "currency": "RUB",
            "purpose": "",
            "quote": match.group(0),
        })
    return {
        "act_type": _act_type(text),
        "date": f"{int(date.group(3)):04d}-{MONTHS[date.group(2).casefold()]:02d}-{int(date.group(1)):02d}" if date else "",
        "number": number.group(1) if number else "",
        "place": "Калининград" if "калининград" in folded[:800] else "",
        "repeal_kind": repeal,
        "has_cofinancing": "софинанс" in folded,
        "amounts": amounts[:8],
    }


def _ask(text):
    payload = dict(
        model="qwen2.5:7b",
        prompt=TASK + "\nТекст акта:\n" + _view(text),
        format="json",
        stream=False,
        options=dict(num_ctx=4096, temperature=0.1, num_predict=700),
    )
    request = Request(
        OLLAMA.rstrip("/") + "/api/generate",
        json.dumps(payload).encode(),
        {"Content-Type": "application/json"},
    )
    with urlopen(request, timeout=180) as response:
        body = json.loads(response.read().decode())
        parsed = json.loads(body["response"])
        return parsed if isinstance(parsed, dict) else {}


def _in_text(quote, text):
    if not isinstance(quote, str) or len(quote.strip()) < 12:
        return False
    return _fold(quote) in _fold(text)


def _kept(model, text, rules):
    operative = []
    for item in model.get("operative") or []:
        if not isinstance(item, dict):
            continue
        quote = item.get("text")
        kind = item.get("kind")
        if kind in KINDS and _in_text(quote, text):
            operative.append({"kind": kind, "text": " ".join(quote.split())[:500]})
    addressees = []
    for item in model.get("addressees") or []:
        if not isinstance(item, dict):
            continue
        name = item.get("name")
        if item.get("audience") in AUDIENCES and isinstance(name, str) and name.strip() and _fold(name) in _fold(text):
            addressees.append({
                "name": " ".join(name.split())[:200],
                "audience": item["audience"],
                "is_group": bool(item.get("is_group")),
            })
    amounts = list(rules["amounts"])
    purposes = [
        item.get("purpose") for item in (model.get("amounts") or [])
        if isinstance(item, dict) and isinstance(item.get("purpose"), str)
    ]
    for amount, purpose in zip(amounts, purposes):
        if purpose.strip():
            amount["purpose"] = " ".join(purpose.split())[:200]
    funding = []
    if rules["has_cofinancing"]:
        for item in model.get("funding") or []:
            if isinstance(item, dict) and isinstance(item.get("source"), str) and _fold(item["source"]) in _fold(text):
                share = item.get("share")
                funding.append({
                    "source": " ".join(item["source"].split())[:200],
                    "share": share if isinstance(share, (int, float)) else None,
                })
    topic = model.get("topic") if model.get("topic") in TOPICS else "иное"
    repeal = rules["repeal_kind"]
    if repeal == "none" and model.get("repeal_kind") in REPEALS and model.get("repeal_kind") != "none":
        if "утрат" in text.casefold():
            repeal = model["repeal_kind"]
    return {
        "act_type": rules["act_type"] or (model.get("act_type") if isinstance(model.get("act_type"), str) else ""),
        "date": rules["date"] or (model.get("date") if isinstance(model.get("date"), str) else ""),
        "number": rules["number"] or (model.get("number") if isinstance(model.get("number"), str) else ""),
        "place": rules["place"] or (model.get("place") if isinstance(model.get("place"), str) else ""),
        "signer_name": model.get("signer_name") if isinstance(model.get("signer_name"), str) else "",
        "signer_position": model.get("signer_position") if isinstance(model.get("signer_position"), str) else "",
        "effective_text": model.get("effective_text") if _in_text(model.get("effective_text"), text) else "",
        "has_basis": bool(model.get("has_basis")),
        "repeal_kind": repeal,
        "has_cofinancing": rules["has_cofinancing"],
        "topic": topic,
        "operative": operative[:12],
        "amounts": [{key: amount[key] for key in ("value", "currency", "purpose")} for amount in amounts],
        "funding": funding[:6],
        "addressees": addressees[:12],
    }


def extract():
    grouped = _load()
    acts = []
    for name in sorted(grouped):
        text = _document(grouped[name])
        rules = _rules(text)
        try:
            model = _ask(text)
            status = "ok"
        except (OSError, ValueError, KeyError):
            model = {}
            status = "unavailable"
        act = _kept(model, text, rules)
        act["file"] = name
        act["model_status"] = status
        act["fragments"] = len(grouped[name])
        acts.append(act)
        print(f"{name} {status} topic={act['topic']} operative={len(act['operative'])}", flush=True)
    OUT.parent.mkdir(exist_ok=True)
    OUT.write_text(json.dumps(acts, ensure_ascii=False, indent=2), encoding="utf-8")
    return len(acts)


if __name__ == "__main__":
    print(extract())
