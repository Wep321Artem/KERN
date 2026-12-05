from __future__ import annotations

import re
from dataclasses import dataclass

import httpx

_LIST_QUERIES = {
    "/docs",
    "/documents",
    "/документы",
    "документы",
    "список",
    "архив",
    "покажи документы",
    "список документов",
    "мои документы",
}
_CHECK_QUERIES = {
    "/checks",
    "/проверки",
    "проверки",
    "замечания",
    "покажи проверки",
    "последние проверки",
}
_STOPWORDS = {
    "найди",
    "найти",
    "покажи",
    "показать",
    "документ",
    "документы",
    "файл",
    "файлы",
    "pdf",
    "в",
    "по",
    "и",
    "за",
    "мне",
    "мой",
    "моя",
    "архиве",
    "архив",
}


class ArchiveError(Exception):
    def __init__(self, kind: str, message: str) -> None:
        super().__init__(message)
        self.kind = kind


@dataclass(frozen=True)
class Finding:
    id: int | None
    kind: str | None
    message: str


@dataclass(frozen=True)
class DocumentCard:
    id: int
    file_name: str
    pdf_page_count: int | None
    reading_method: str | None
    created_at: str | None
    status: str | None
    act_type: str | None = None
    header_authority: str | None = None
    header_check_note: str | None = None


@dataclass(frozen=True)
class CheckCard:
    document_id: int
    file_name: str | None
    status: str | None
    summary: str | None
    created_at: str | None
    findings: tuple[Finding, ...] = ()


@dataclass(frozen=True)
class DocumentView:
    document: DocumentCard
    check: CheckCard | None = None


@dataclass(frozen=True)
class ArchiveReply:
    mode: str
    cards: tuple[DocumentView, ...] = ()
    checks: tuple[CheckCard, ...] = ()
    notice: str | None = None


def parse_document(item: object) -> DocumentCard | None:
    if not isinstance(item, dict):
        return None
    doc_id = _as_int(item.get("id"))
    if doc_id is None:
        return None
    name = item.get("fileName") or item.get("file_name") or "документ"
    if not isinstance(name, str) or not name.strip():
        name = "документ"
    return DocumentCard(
        id=doc_id,
        file_name=name.strip(),
        pdf_page_count=_as_int(item.get("pdfPageCount") if "pdfPageCount" in item else item.get("pdf_page_count")),
        reading_method=_text(item.get("readingMethod") or item.get("reading_method")),
        created_at=_text(item.get("createdAt") or item.get("created_at")),
        status=_text(item.get("status")),
        act_type=_text(item.get("actType") or item.get("act_type")),
        header_authority=_text(item.get("headerAuthority") or item.get("header_authority")),
        header_check_note=_text(item.get("headerCheckNote") or item.get("header_check_note")),
    )


def parse_check(item: object) -> CheckCard | None:
    if not isinstance(item, dict):
        return None
    doc_id = _as_int(item.get("documentId") if "documentId" in item else item.get("document_id"))
    if doc_id is None:
        return None
    raw_findings = item.get("findings") or []
    findings: list[Finding] = []
    if isinstance(raw_findings, list):
        for raw in raw_findings:
            if not isinstance(raw, dict):
                continue
            message = raw.get("message")
            if not isinstance(message, str) or not message.strip():
                continue
            findings.append(
                Finding(
                    id=_as_int(raw.get("id")),
                    kind=_text(raw.get("kind")),
                    message=message.strip(),
                )
            )
    return CheckCard(
        document_id=doc_id,
        file_name=_text(item.get("fileName") or item.get("file_name")),
        status=_text(item.get("status")),
        summary=_text(item.get("summary")),
        created_at=_text(item.get("createdAt") or item.get("created_at")),
        findings=tuple(findings),
    )


def classify_query(query: str) -> tuple[str, int | None]:
    text = " ".join(query.replace("ё", "е").replace("Ё", "е").split())
    low = text.lower()
    first = low.split(" ", 1)[0]
    if "@" in first:
        first = first.split("@", 1)[0]
    if low in _LIST_QUERIES or first in {"/docs", "/documents", "/документы"}:
        return "documents", None
    if low in _CHECK_QUERIES or first in {"/checks", "/проверки"}:
        return "checks", None
    match = re.fullmatch(r"(?:документ|карточка|id|#)\s*(\d+)", low) or re.fullmatch(r"(\d+)", low)
    if match:
        return "document", int(match.group(1))
    return "filter", None


def query_tokens(query: str) -> list[str]:
    words = re.findall(r"[0-9a-zа-я._+-]{2,}", query.lower().replace("ё", "е"))
    return [word for word in words if word not in _STOPWORDS]


def personnel_matches(document: DocumentCard, check: CheckCard | None, tokens: list[str]) -> bool:
    """Совпадение по шапке и замечаниям. Полного текста акта в архиве для бота нет."""
    if not tokens:
        return False
    parts = [document.act_type or "", document.header_authority or "", document.header_check_note or ""]
    if check is not None:
        parts.append(check.summary or "")
        parts.extend(finding.message for finding in check.findings)
    haystack = _fold(" ".join(parts))
    return all(token in haystack for token in tokens)


def document_matches(document: DocumentCard, check: CheckCard | None, tokens: list[str]) -> bool:
    if not tokens:
        return True
    return score_document(document, check, tokens) == len(tokens)


def score_document(document: DocumentCard, check: CheckCard | None, tokens: list[str]) -> int:
    if not tokens:
        return 0
    haystack = _search_blob(document, check)
    return sum(1 for token in tokens if _token_hit(token, haystack))


def _search_blob(document: DocumentCard, check: CheckCard | None) -> str:
    parts = [
        document.file_name,
        document.act_type or "",
        document.header_authority or "",
        document.header_check_note or "",
    ]
    if check is not None:
        parts.extend([check.summary or "", check.file_name or ""])
        parts.extend(finding.message for finding in check.findings)
    return _fold(" ".join(parts))


def _token_hit(token: str, haystack: str) -> bool:
    folded = _fold(token)
    if folded in haystack:
        return True
    stem = _stem(folded)
    return len(stem) >= 3 and stem in haystack


def _stem(token: str) -> str:
    for ending in (
        "иями",
        "ями",
        "ами",
        "ого",
        "ему",
        "ому",
        "ыми",
        "ими",
        "ая",
        "яя",
        "ое",
        "ее",
        "ый",
        "ий",
        "ой",
        "ых",
        "их",
        "ов",
        "ев",
        "ам",
        "ям",
        "ах",
        "ях",
        "ом",
        "ем",
        "ую",
        "юю",
        "а",
        "я",
        "ы",
        "и",
        "у",
        "ю",
        "е",
        "о",
    ):
        if token.endswith(ending) and len(token) - len(ending) >= 3:
            return token[: -len(ending)]
    return token


def _keep_score(hits: int, total: int) -> bool:
    if hits <= 0:
        return False
    if total <= 2:
        return True
    return hits >= 2


class ArchiveApi:
    def __init__(
        self,
        client: httpx.AsyncClient,
        base_url: str,
        *,
        token: str | None = None,
        timeout: float = 30,
        limit: int = 5,
    ) -> None:
        self._client = client
        self._base = base_url.rstrip("/")
        self._token = token
        self._timeout = timeout
        self._limit = limit

    async def login(self, login: str, password: str) -> str:
        try:
            response = await self._client.request(
                "POST",
                self._base + "/api/login",
                json={"login": login, "password": password},
                headers={"Accept": "application/json"},
                timeout=self._timeout,
            )
        except httpx.TimeoutException as exc:
            raise ArchiveError("timeout", "Архив не ответил вовремя") from exc
        except httpx.HTTPError as exc:
            raise ArchiveError("unavailable", "Сервер архива недоступен") from exc
        if response.status_code in {400, 401}:
            raise ArchiveError("unauthorized", "Неверный логин или пароль")
        if response.status_code >= 400:
            raise ArchiveError("unavailable", f"Архив ответил {response.status_code}")
        try:
            payload = response.json()
        except ValueError as exc:
            raise ArchiveError("bad_response", "Сервер архива вернул не JSON") from exc
        token = _access_token(payload)
        if token is None:
            raise ArchiveError("bad_response", "Сервер архива не вернул token")
        return token

    async def verify_token(self, token: str) -> None:
        await self.list_documents(token=token)

    async def answer(self, query: str, *, token: str | None = None) -> ArchiveReply:
        kind, doc_id = classify_query(query)
        if kind == "checks":
            checks = await self.list_checks(token=token)
            return ArchiveReply(mode="checks", checks=tuple(checks[: self._limit]))
        if kind == "document" and doc_id is not None:
            return await self._one(doc_id, token=token)
        documents = await self.list_documents(token=token)
        checks = await self.list_checks(token=token)
        by_id = {item.document_id: item for item in checks}
        if kind == "documents":
            chosen = documents[: self._limit]
        else:
            tokens = query_tokens(query)
            if not tokens:
                chosen = documents[: self._limit]
            else:
                scored = [
                    (score_document(item, by_id.get(item.id), tokens), item)
                    for item in documents
                ]
                scored = [pair for pair in scored if _keep_score(pair[0], len(tokens))]
                scored.sort(key=lambda pair: pair[0], reverse=True)
                chosen = [item for _, item in scored][: self._limit]
        return await self._pack(chosen, by_id, token=token)

    async def answer_personnel(self, query: str, *, token: str | None = None) -> ArchiveReply:
        tokens = query_tokens(query)
        if not tokens:
            return ArchiveReply(mode="empty")
        documents = await self.list_documents(token=token)
        checks = await self.list_checks(token=token)
        by_id = {item.document_id: item for item in checks}
        chosen = [item for item in documents if personnel_matches(item, by_id.get(item.id), tokens)]
        return await self._pack(chosen[: self._limit], by_id, token=token)

    async def _pack(
        self,
        chosen: list[DocumentCard],
        by_id: dict[int, CheckCard],
        *,
        token: str | None,
    ) -> ArchiveReply:
        if not chosen:
            return ArchiveReply(mode="empty")
        if len(chosen) == 1:
            return await self._one(chosen[0].id, token=token)
        return ArchiveReply(
            mode="cards",
            cards=tuple(DocumentView(item, by_id.get(item.id)) for item in chosen),
        )

    async def list_documents(self, *, token: str | None = None) -> list[DocumentCard]:
        payload = await self._json("GET", "/api/documents", token=token)
        return _cards(payload, parse_document)

    async def get_document(self, doc_id: int, *, token: str | None = None) -> DocumentCard:
        payload = await self._json("GET", f"/api/documents/{doc_id}", token=token)
        card = parse_document(payload)
        if card is None:
            raise ArchiveError("bad_response", "Сервер архива вернул карточку без id")
        return card

    async def get_check(self, doc_id: int, *, token: str | None = None) -> CheckCard | None:
        try:
            payload = await self._json("GET", f"/api/documents/{doc_id}/check", token=token)
        except ArchiveError as exc:
            if exc.kind == "not_found":
                return None
            raise
        check = parse_check(payload)
        if check is None:
            raise ArchiveError("bad_response", "Сервер архива вернул проверку без documentId")
        return check

    async def list_checks(self, *, token: str | None = None) -> list[CheckCard]:
        payload = await self._json("GET", "/api/checks", token=token)
        return _cards(payload, parse_check)

    async def download_file(self, doc_id: int, *, token: str | None = None) -> bytes | None:
        used = token if token is not None else self._token
        if not used:
            raise ArchiveError("unauthorized", "Архив требует авторизацию")
        try:
            response = await self._client.request(
                "GET",
                f"{self._base}/api/documents/{doc_id}/file",
                headers={"Authorization": f"Bearer {used}", "Accept": "application/pdf,application/octet-stream,*/*"},
                timeout=self._timeout,
            )
        except httpx.TimeoutException as exc:
            raise ArchiveError("timeout", "Архив не ответил вовремя") from exc
        except httpx.HTTPError as exc:
            raise ArchiveError("unavailable", "Сервер архива недоступен") from exc
        if response.status_code == 404:
            return None
        if response.status_code == 401:
            raise ArchiveError("unauthorized", _error_text(response) or "Архив требует авторизацию")
        if response.status_code >= 400:
            raise ArchiveError("unavailable", _error_text(response) or f"Архив ответил {response.status_code}")
        if not response.content:
            return None
        return response.content

    async def _one(self, doc_id: int, *, token: str | None = None) -> ArchiveReply:
        try:
            document = await self.get_document(doc_id, token=token)
        except ArchiveError as exc:
            if exc.kind == "not_found":
                return ArchiveReply(mode="empty")
            raise
        check = await self.get_check(doc_id, token=token)
        return ArchiveReply(mode="cards", cards=(DocumentView(document, check),))

    async def _json(self, method: str, path: str, *, token: str | None = None) -> object:
        used = token if token is not None else self._token
        if not used:
            raise ArchiveError("unauthorized", "Архив требует авторизацию")
        try:
            response = await self._client.request(
                method,
                self._base + path,
                headers={
                    "Authorization": f"Bearer {used}",
                    "Accept": "application/json",
                },
                timeout=self._timeout,
            )
        except httpx.TimeoutException as exc:
            raise ArchiveError("timeout", "Архив не ответил вовремя") from exc
        except httpx.HTTPError as exc:
            raise ArchiveError("unavailable", "Сервер архива недоступен") from exc
        if response.status_code == 401:
            raise ArchiveError("unauthorized", _error_text(response) or "Архив требует авторизацию")
        if response.status_code == 404:
            raise ArchiveError("not_found", _error_text(response) or "Не найдено")
        if response.status_code >= 400:
            raise ArchiveError("unavailable", _error_text(response) or f"Архив ответил {response.status_code}")
        try:
            return response.json()
        except ValueError as exc:
            raise ArchiveError("bad_response", "Сервер архива вернул не JSON") from exc


def _cards(payload: object, parse) -> list:
    if not isinstance(payload, list):
        raise ArchiveError("bad_response", "Сервер архива вернул не список")
    cards = []
    for item in payload:
        parsed = parse(item)
        if parsed is not None:
            cards.append(parsed)
    return cards


def _access_token(payload: object) -> str | None:
    if not isinstance(payload, dict):
        return None
    for key in ("token", "accessToken", "access_token", "jwt"):
        value = payload.get(key)
        if isinstance(value, str) and value.strip():
            return value.strip()
    return None


def _error_text(response: httpx.Response) -> str | None:
    try:
        payload = response.json()
    except ValueError:
        return None
    if isinstance(payload, dict):
        message = payload.get("error") or payload.get("message")
        if isinstance(message, str) and message.strip():
            return message.strip()
    return None


def _text(value: object) -> str | None:
    if isinstance(value, str) and value.strip():
        return value.strip()
    return None


def _as_int(value: object) -> int | None:
    if isinstance(value, bool) or value is None:
        return None
    if isinstance(value, int):
        return value
    if isinstance(value, str) and value.strip().isdigit():
        return int(value.strip())
    return None


def _fold(value: str) -> str:
    return value.lower().replace("ё", "е")
