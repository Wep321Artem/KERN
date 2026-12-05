import json
import os
from urllib.error import HTTPError
from urllib.request import Request, urlopen

BATCH_SIZE = 100


def publish_markers(markers):
    """Входит в API и сохраняет карточки в таблицу DocumentMarkers."""
    if not markers:
        return 0
    base = os.environ.get("HACK_API_URL", "http://127.0.0.1:5212").rstrip("/")
    token = _token(base)
    saved = 0
    for start in range(0, len(markers), BATCH_SIZE):
        batch = markers[start:start + BATCH_SIZE]
        status, body = _send(base + "/api/documents/batch", batch, token)
        if status != 200:
            raise SystemExit(f"API не сохранило карточки ({status}): {body}")
        saved += len(json.loads(body))
    return saved


def _token(base):
    email = os.environ.get("HACK_API_EMAIL", "kant@hack.local")
    password = os.environ.get("HACK_API_PASSWORD", "kant-doc-pass")
    status, body = _send(base + "/api/login", {"email": email, "password": password})
    if status == 401:
        created, message = _send(
            base + "/api/register",
            {"name": "КантДок", "email": email, "password": password},
        )
        if created not in (200, 409):
            raise SystemExit(f"API не зарегистрировало учётную запись ({created}): {message}")
        status, body = _send(base + "/api/login", {"email": email, "password": password})
    if status != 200:
        raise SystemExit(f"API не пустило сервис ({status}): {body}")
    token = body.strip().strip('"')
    if "." not in token:
        raise SystemExit("API не вернуло токен.")
    return token


def _send(url, payload, token=None):
    headers = {"Content-Type": "application/json"}
    if token:
        headers["Authorization"] = "Bearer " + token
    request = Request(url, json.dumps(payload).encode(), headers, method="POST")
    try:
        with urlopen(request, timeout=120) as response:
            return response.status, response.read().decode()
    except HTTPError as error:
        return error.code, error.read().decode(errors="replace")
