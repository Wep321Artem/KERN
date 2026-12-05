from __future__ import annotations

import asyncio
from pathlib import Path

import httpx
import pytest
from fastapi.testclient import TestClient

from lint_max_bot.app import build_app
from lint_max_bot.archive_api import (
    ArchiveApi,
    ArchiveError,
    ArchiveReply,
    CheckCard,
    DocumentCard,
    DocumentView,
    Finding,
    classify_query,
    document_matches,
    score_document,
    personnel_matches,
    parse_check,
    parse_document,
)
from datetime import datetime, timedelta

from lint_max_bot.gost import answer_gost
from lint_max_bot.handler import (
    AUTH_REQUIRED,
    AUTHORIZED,
    BUSY,
    HELP,
    PASSWORD_KEYS,
    PASSWORD_PROMPT,
    REGIONS_PROMPT,
    GOST_PROMPT,
    UNAUTHORIZED,
    VOICE_EMPTY,
    LintBot,
    render_reply,
)

TOKEN = "eyJhbGciOiJub25lIn0.eyJzdWIiOiIxIn0.c2lnbmF0dXJl"
from lint_max_bot.max_api import MaxApiError, _parse_response
from lint_max_bot.tls import build_ssl_context


ROOT_CA = Path(__file__).resolve().parent.parent / "certs" / "russian_trusted_root_ca.pem"


class FakeMax:
    def __init__(self) -> None:
        self.sent: list[tuple[int, str]] = []
        self.edited: list[tuple[str, str]] = []
        self.actions: list[int] = []
        self.deleted: list[str] = []
        self.keyboards: list = []
        self.callbacks: list[tuple[str, str]] = []
        self.files: list[tuple[int, str, bytes, str]] = []

    async def typing(self, chat_id: int) -> None:
        self.actions.append(chat_id)

    async def send_text(self, chat_id: int, text: str, buttons: list | None = None) -> str:
        self.sent.append((chat_id, text))
        self.keyboards.append(buttons)
        return f"mid-{len(self.sent)}"

    async def answer_callback(self, callback_id: str, notification: str) -> None:
        self.callbacks.append((callback_id, notification))

    async def edit_text(self, message_id: str, text: str, attachments: list | None = None) -> None:
        self.edited.append((message_id, text))

    async def delete_message(self, message_id: str) -> None:
        self.deleted.append(message_id)

    async def send_file(self, chat_id: int, filename: str, content: bytes, text: str) -> str | None:
        self.files.append((chat_id, filename, content, text))
        return f"file-{len(self.files)}"


class FakeArchive:
    def __init__(self, reply: ArchiveReply | None = None, error: ArchiveError | None = None) -> None:
        self.reply = reply or ArchiveReply(mode="empty")
        self.error = error
        self.queries: list[str] = []
        self.verified: list[str] = []
        self.verify_error: ArchiveError | None = None
        self.login_error: ArchiveError | None = None
        self.logins: list[tuple[str, str]] = []
        self.file: bytes | None = None
        self.downloads: list[int] = []

    async def login(self, login: str, password: str) -> str:
        self.logins.append((login, password))
        if self.login_error:
            raise self.login_error
        return TOKEN

    async def verify_token(self, token: str) -> None:
        self.verified.append(token)
        if self.verify_error:
            raise self.verify_error

    async def answer(self, query: str, *, token: str | None = None) -> ArchiveReply:
        self.queries.append(query)
        if self.error:
            raise self.error
        return self.reply

    async def download_file(self, doc_id: int, *, token: str | None = None) -> bytes | None:
        self.downloads.append(doc_id)
        return self.file


class GateArchive(FakeArchive):
    def __init__(self) -> None:
        super().__init__(
            ArchiveReply(
                mode="cards",
                cards=(
                    DocumentView(
                        DocumentCard(1, "statement.pdf", 3, "upload", "2026-12-05T10:00:00Z", "review")
                    ),
                ),
            )
        )
        self.started = asyncio.Event()
        self.release = asyncio.Event()

    async def answer(self, query: str, *, token: str | None = None) -> ArchiveReply:
        self.queries.append(query)
        self.started.set()
        await self.release.wait()
        return self.reply


def _message(text: str | None, mid: str, *, chat_type: str = "dialog", attachments: list | None = None) -> dict:
    return {
        "update_type": "message_created",
        "timestamp": 1,
        "message": {
            "sender": {"user_id": 7, "is_bot": False, "first_name": "Анна"},
            "recipient": {"chat_id": 42, "chat_type": chat_type, "user_id": 7},
            "body": {"mid": mid, "seq": 1, "text": text, "attachments": attachments or []},
        },
    }


def test_password_keyboard_has_symbols() -> None:
    from lint_max_bot.handler import _password_keyboard

    labels = [button["text"] for row in _password_keyboard("sym", False) for button in row]
    assert {"!", "#", "@", ".", "_"}.issubset(labels)
    modes = [button["payload"] for row in _password_keyboard("lat", False) for button in row]
    assert "pwm:sym" in modes


def test_parse_archive_payloads() -> None:
    card = parse_document(
        {
            "id": 4,
            "fileName": "statement.pdf",
            "pdfPageCount": 3,
            "readingMethod": "upload",
            "createdAt": "2026-12-05T10:00:00Z",
            "status": "review",
            "actType": "заявление",
            "headerAuthority": "Минцифры",
        }
    )
    assert card is not None
    assert card.file_name == "statement.pdf"
    assert card.act_type == "заявление"
    check = parse_check(
        {
            "documentId": 4,
            "status": "review",
            "summary": "Не хватает приложения",
            "findings": [{"id": 1, "kind": "missing", "message": "Нет файла приложения"}],
        }
    )
    assert check is not None
    assert check.findings[0].kind == "missing"
    assert classify_query("12") == ("document", 12)
    assert classify_query("проверки") == ("checks", None)
    assert document_matches(card, check, ["statement"])
    assert not document_matches(card, check, ["смета"])
    assert personnel_matches(card, check, ["минцифры"])
    assert not personnel_matches(card, check, ["statement"])
    similar = DocumentCard(8, "умный город.pdf", 2, "upload", None, "checked", header_authority="Республика Татарстан")
    assert score_document(similar, None, ["умного", "города"]) == 2
    assert score_document(similar, None, ["смета"]) == 0


def test_render_is_plain_fields() -> None:
    reply = ArchiveReply(
        mode="cards",
        cards=(
            DocumentView(
                DocumentCard(4, "act.pdf", 3, "upload", "2026-12-05T00:00:00Z", "checked", header_authority="Орган"),
                CheckCard(4, "act.pdf", "checked", "чисто", None, (Finding(1, "header", "шапка"),)),
            ),
        ),
    )
    text = render_reply(reply)
    assert "act.pdf" in text
    assert "Нашёл 1 документ." in text
    assert "проверен" in text
    assert "чисто" in text
    assert "<b>" not in text


def _press_menu(payload: str, cid: str) -> dict:
    return _press(payload, cid)


def _press(payload: str, cid: str) -> dict:
    return {
        "update_type": "message_callback",
        "timestamp": 4,
        "callback": {"callback_id": cid, "payload": payload, "user": {"user_id": 7, "is_bot": False}},
        "message": {
            "sender": {"user_id": 1, "is_bot": True},
            "recipient": {"chat_id": 42, "chat_type": "dialog"},
            "body": {"mid": "bot-pw", "text": "Пароль:"},
        },
    }


async def _sign_in(bot: LintBot, messenger: FakeMax, mark: str = "a") -> None:
    await bot.handle(_message("anna", f"login-{mark}"))
    assert messenger.sent[-1][1] == PASSWORD_PROMPT
    assert any(button.get("payload") == "pwc:ok" for row in messenger.keyboards[-1] for button in row)
    for index, char in enumerate("secret"):
        await bot.handle(_press(f"pwc:{char}", f"pw-{mark}-{index}"))
        assert messenger.edited[-1][1] == f"Пароль: {'•' * (index + 1)}"
    await bot.handle(_message("secret", f"typed-{mark}"))
    assert messenger.sent[-1][1] == PASSWORD_KEYS
    assert messenger.edited[-1][1] == "Пароль: ••••••"
    await bot.handle(_press("pwc:ok", f"pw-{mark}-ok"))
    assert messenger.edited[-1][1] == "Пароль: ••••••"
    assert "secret" not in "\n".join(text for _, text in messenger.sent + messenger.edited)
    assert messenger.sent[-1][1] == AUTHORIZED


def test_dialogue() -> None:
    asyncio.run(_dialogue())


async def _dialogue() -> None:
    archive = FakeArchive(
        ArchiveReply(
            mode="cards",
            cards=(
                DocumentView(
                    DocumentCard(4, "statement.pdf", 3, "upload", "2026-12-05T00:00:00Z", "review"),
                    CheckCard(4, "statement.pdf", "review", "Не хватает приложения", None),
                ),
            ),
        )
    )
    messenger = FakeMax()
    bot = LintBot(messenger, archive, reply_interval=0)
    await bot.handle({"update_type": "bot_started", "timestamp": 10, "chat_id": 42, "user": {"user_id": 7}})
    assert messenger.sent[-1][1] == AUTH_REQUIRED
    await bot.handle({"update_type": "bot_started", "timestamp": 11, "chat_id": 42, "user": {"user_id": 7}})
    await bot.handle(_press("pwc:a", "stale-key"))
    await bot.handle(_press("pwm:sym", "stale-mode"))
    assert [text for _, text in messenger.sent].count(AUTH_REQUIRED) == 1
    bot._login_asked[42] = 0
    await bot.handle({"update_type": "bot_started", "timestamp": 12, "chat_id": 42, "user": {"user_id": 7}})
    assert [text for _, text in messenger.sent].count(AUTH_REQUIRED) == 2
    await _sign_in(bot, messenger)
    await bot.handle(_message("/help", "m-help"))
    assert archive.queries == []
    assert messenger.sent[-1][1] == HELP
    assert messenger.keyboards[-1][2][0]["payload"] == "gost"
    await bot.handle(
        _message(
            None,
            "m-voice",
            attachments=[{"type": "audio", "transcription": "statement", "payload": {"url": "u", "token": "t"}}],
        )
    )
    assert archive.queries[-1] == "statement"
    assert "statement.pdf" in messenger.sent[-1][1]
    assert "на проверке" in messenger.sent[-1][1]
    assert "Не хватает приложения" in messenger.sent[-1][1]
    assert messenger.keyboards[-1][0][0]["payload"] == "detail:4"
    await bot.handle(
        _message(None, "m-novoice", attachments=[{"type": "audio", "transcription": None, "payload": {"url": "u", "token": "t"}}])
    )
    assert messenger.sent[-1][1] == VOICE_EMPTY
    await bot.handle(_message("ещё раз", "m-voice"))
    assert archive.queries == ["statement"]


def test_three_actions_after_login() -> None:
    asyncio.run(_three_actions())


async def _three_actions() -> None:
    archive = FakeArchive(
        ArchiveReply(
            mode="cards",
            cards=(
                DocumentView(
                    DocumentCard(4, "умный город.pdf", 3, "upload", None, "checked", header_authority="Республика Татарстан"),
                    CheckCard(4, "умный город.pdf", "checked", "внедрение платформы", None),
                ),
            ),
        )
    )
    archive.file = b"%PDF"
    messenger = FakeMax()
    bot = LintBot(messenger, archive, reply_interval=0)
    await bot.handle(_message("go", "prompt"))
    await _sign_in(bot, messenger)
    await bot.handle(_press_menu("regions", "cb-regions"))
    assert messenger.callbacks[-1] == ("cb-regions", "Антидубль")
    assert messenger.sent[-1][1] == REGIONS_PROMPT
    await bot.handle(_message("умный город", "region-q"))
    assert archive.queries == ["умный город"]
    assert "Регион: Республика Татарстан" in messenger.sent[-1][1]
    assert "Похожая практика" in messenger.sent[-1][1]
    assert messenger.files[-1][1] == "умный город.pdf"
    await bot.handle(_press_menu("gost", "cb-gost"))
    assert messenger.sent[-1][1] == GOST_PROMPT
    await bot.handle(_message("какие поля", "gost-q"))
    assert archive.queries == ["умный город"]
    assert "20 мм" in messenger.sent[-1][1]
    text = answer_gost("подпись")
    assert "И.о." in text
    assert "не официальный текст" in text


def test_region_showcase_adapts_subject() -> None:
    asyncio.run(_region_showcase())


async def _region_showcase() -> None:
    archive = FakeArchive(ArchiveReply(mode="empty"))
    messenger = FakeMax()
    bot = LintBot(messenger, archive, reply_interval=0)
    await bot.handle(_message("go", "prompt"))
    await _sign_in(bot, messenger, "show")
    await bot.handle(_press_menu("regions", "cb-show"))
    draft = 'Организация мероприятий по проекту "Умный город" и внедрение систем видеонаблюдения'
    await bot.handle(_message(draft, "draft"))
    assert archive.queries == []
    assert "Смоленской области" in messenger.sent[-1][1]
    assert "№ 104 от 14.04.2024" in messenger.sent[-1][1]
    assert messenger.keyboards[-1][1][0]["payload"] == "region:adapt"
    await bot.handle(_press_menu("region:adapt", "cb-adapt"))
    adapted = messenger.sent[-1][1]
    assert "Субъект заменён: Смоленская область → наш регион." in adapted
    assert "на территории нашего региона" in adapted
    assert "Смоленской области" not in adapted


def test_errors_and_ignores() -> None:
    asyncio.run(_errors())


async def _errors() -> None:
    archive = FakeArchive(error=ArchiveError("unauthorized", "нет токена"))
    messenger = FakeMax()
    bot = LintBot(messenger, archive, reply_interval=0)
    await bot.handle(_message("statement", "g1", chat_type="chat"))
    assert archive.queries == []
    own = _message("statement", "b1")
    own["message"]["sender"]["is_bot"] = True
    await bot.handle(own)
    assert archive.queries == []
    await bot.handle(_message("statement", "d1"))
    assert messenger.sent[-1][1] == AUTH_REQUIRED
    assert archive.queries == []
    await bot.handle(_message("anna", "d2"))
    assert messenger.sent[-1][1] == PASSWORD_PROMPT
    archive.login_error = ArchiveError("unauthorized", "нет")
    await bot.handle(_message("secret", "d3"))
    assert archive.logins == []
    assert messenger.sent[-1][1] == PASSWORD_KEYS
    for index, char in enumerate("secret"):
        await bot.handle(_press(f"pwc:{char}", f"err-{index}"))
    await bot.handle(_press("pwc:ok", "err-ok"))
    assert archive.logins == [("anna", "secret")]
    assert messenger.edited[-1][1] == "Пароль: ••••••"
    assert "secret" not in "\n".join(text for _, text in messenger.sent + messenger.edited)
    assert [text for _, text in messenger.sent[-2:]] == [UNAUTHORIZED, AUTH_REQUIRED]
    assert archive.queries == []


def test_second_query_waits() -> None:
    asyncio.run(_busy())


async def _busy() -> None:
    archive = GateArchive()
    messenger = FakeMax()
    bot = LintBot(messenger, archive, reply_interval=0)
    await bot.handle(_message("go", "prompt"))
    await _sign_in(bot, messenger)
    first = asyncio.create_task(bot.handle(_message("statement", "a1")))
    await archive.started.wait()
    await bot.handle(_message("другие", "a2"))
    assert any(text == BUSY for _, text in messenger.sent)
    archive.release.set()
    await first
    assert any("statement.pdf" in text for _, text in messenger.sent)


def test_session_expires_and_reset() -> None:
    asyncio.run(_session_expires_and_reset())


async def _session_expires_and_reset() -> None:
    clock = {"now": datetime(2026, 12, 5, 2, 0)}
    archive = FakeArchive(
        ArchiveReply(
            mode="cards",
            cards=(DocumentView(DocumentCard(4, "statement.pdf", 3, "upload", None, "review")),),
        )
    )
    messenger = FakeMax()
    bot = LintBot(
        messenger,
        archive,
        reply_interval=0,
        session_ttl=timedelta(hours=12),
        now=lambda: clock["now"],
    )
    await bot.handle(_message("statement", "before"))
    assert messenger.sent[-1][1] == AUTH_REQUIRED
    assert archive.queries == []
    await _sign_in(bot, messenger, "1")
    await bot.handle(_message("statement", "during"))
    assert archive.queries == ["statement"]
    clock["now"] = clock["now"] + timedelta(hours=12)
    await bot.handle(_message("statement", "later"))
    assert archive.queries == ["statement", "statement"]


def test_webhook_checks_secret() -> None:
    class Recorder:
        def __init__(self) -> None:
            self.updates: list[dict] = []

        async def handle(self, update: dict) -> None:
            self.updates.append(update)

    secret = "webhook-secret"
    app = build_app(Recorder(), secret)
    client = TestClient(app)
    assert client.post("/webhook", json={"update_type": "bot_started"}).status_code == 401
    ok = client.post(
        "/webhook",
        json={"update_type": "bot_started", "timestamp": 1, "chat_id": 1},
        headers={"X-Max-Bot-Api-Secret": secret},
    )
    assert ok.status_code == 200
    for _ in range(50):
        if app.state.bot.updates:
            break
        client.get("/health")
    assert app.state.bot.updates[0]["update_type"] == "bot_started"


def test_max_error_body() -> None:
    response = httpx.Response(401, json={"code": "verify.token", "message": "Invalid token"})
    with pytest.raises(MaxApiError) as caught:
        _parse_response(response)
    assert caught.value.code == "verify.token"


def test_root_ca_loads() -> None:
    context = build_ssl_context(ROOT_CA)
    assert context.verify_mode == __import__("ssl").CERT_REQUIRED


def test_archive_client_uses_bearer_and_paths() -> None:
    asyncio.run(_client())


async def _client() -> None:
    seen: list[tuple[str, str]] = []

    def handle(request: httpx.Request) -> httpx.Response:
        seen.append((request.method, request.url.path))
        assert request.headers["authorization"] == "Bearer jwt"
        if request.url.path == "/api/documents":
            return httpx.Response(
                200,
                json=[{"id": 4, "fileName": "statement.pdf", "pdfPageCount": 3, "status": "review"}],
            )
        if request.url.path == "/api/documents/4":
            return httpx.Response(
                200,
                json={"id": 4, "fileName": "statement.pdf", "pdfPageCount": 3, "status": "review", "actType": "заявление"},
            )
        if request.url.path == "/api/documents/4/check":
            return httpx.Response(404, json={"error": "Файл не найден."})
        if request.url.path == "/api/checks":
            return httpx.Response(200, json=[])
        return httpx.Response(500, json={"error": "нет"})

    transport = httpx.MockTransport(handle)
    async with httpx.AsyncClient(transport=transport, base_url="http://archive") as client:
        api = ArchiveApi(client, "http://archive", token="jwt", timeout=5, limit=5)
        reply = await api.answer("statement")
        missing = await api.get_check(4)
    assert missing is None
    assert reply.cards[0].document.act_type == "заявление"
    assert reply.cards[0].check is None
    assert ("GET", "/api/documents") in seen
    assert ("GET", "/api/documents/4/check") in seen
