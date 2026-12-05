from __future__ import annotations

import asyncio
import logging
import time
from collections import OrderedDict
from collections.abc import Callable
from datetime import datetime, timedelta

from lint_max_bot.archive_api import ArchiveApi, ArchiveError, ArchiveReply, CheckCard, DocumentView
from lint_max_bot.gost import answer_gost
from lint_max_bot.max_api import MaxApi, MaxApiError
from lint_max_bot.regions import (
    matches_showcase,
    showcase_adapted,
    showcase_keyboard,
    showcase_plaque,
    showcase_wording,
)
from lint_max_bot.sessions import SessionStore

log = logging.getLogger(__name__)

BUSY = "Ещё ищу предыдущий запрос. Подождите немного."
VOICE_EMPTY = "Не разобрал голосовое. Напишите запрос текстом."
EMPTY_QUERY = "Напишите запрос текстом."
NOTHING = (
    "По вашему запросу ничего не найдено. "
    "Попробуйте переформулировать или указать более точные ключевые слова."
)
TIMEOUT = "Архив не ответил вовремя. Попробуйте ещё раз."
UNAVAILABLE = "Сервер архива сейчас недоступен."
BAD_RESPONSE = "Архив прислал ответ, который не удалось разобрать."
UNAUTHORIZED = "Неверная почта или пароль. Введите почту ещё раз."
LOGIN_PROMPT = "Введите почту"
PASSWORD_PROMPT = "Пароль:"
PASSWORD_KEYS = "Пароль набирается только кнопками."
AUTH_REQUIRED = LOGIN_PROMPT
WELCOME = (
    "Привет! Я — ИИ-ассистент Линт 📄\n"
    "Напишите своими словами, какой документ нужен, и я пришлю файл.\n"
    "Или выберите кнопку: похожая практика других регионов либо подсказка новичку по ГОСТу."
)
AUTHORIZED = WELCOME
HELP = (
    "Три действия после входа:\n"
    "• Запросить документ — напишите тему своими словами, пришлю файл\n"
    "• Антидубль — короткая подсказка, где уже есть похожая практика и какой это регион\n"
    "• Помощник по ГОСТу — оформление по краткому конспекту ГОСТ Р 7.0.97-2025\n\n"
    "Можно сразу написать запрос: он ищет документ."
)
REQUEST_PROMPT = "Напишите, какой документ нужен, своими словами. Например: умный город за 2024 год."
REGIONS_PROMPT = (
    "Вставьте строку из черновика.\n"
    "Пример: Организация мероприятий по проекту «Умный город» и внедрение систем видеонаблюдения."
)
GOST_PROMPT = "Спросите про оформление по ГОСТ Р 7.0.97-2025. Например: поля, дата, подпись или штрих-код."
FAILED = "Не получилось обработать сообщение. Попробуйте ещё раз."
MAIN_KEYBOARD = [
    [{"type": "callback", "text": "Запросить документ", "payload": "request"}],
    [{"type": "callback", "text": "Антидубль", "payload": "regions"}],
    [{"type": "callback", "text": "Помощник по ГОСТу", "payload": "gost"}],
]
_TEXT_LIMIT = 4000

_SEEN_LIMIT = 2000


class LintBot:
    def __init__(
        self,
        max_api: MaxApi,
        archive_api: ArchiveApi,
        *,
        reply_interval: float = 0.55,
        session_ttl: timedelta = timedelta(hours=12),
        now: Callable[[], datetime] | None = None,
    ) -> None:
        self._max = max_api
        self._archive = archive_api
        self._reply_interval = reply_interval
        self._sessions = SessionStore(session_ttl, now=now)
        self._intent: dict[int, str] = {}
        self._pending: dict[int, str | None] = {}
        self._login_asked: dict[int, float] = {}
        self._pw: dict[int, str] = {}
        self._pw_mid: dict[int, str] = {}
        self._pw_mode: dict[int, str] = {}
        self._pw_shift: dict[int, bool] = {}
        self._seen: OrderedDict[str, None] = OrderedDict()
        self._busy: set[int] = set()

    async def handle(self, update: dict) -> None:
        key = _update_key(update)
        if key in self._seen:
            log.info("duplicate update skipped: %s", key)
            return
        self._remember(key)
        try:
            kind = update.get("update_type")
            if kind == "bot_started":
                await self._on_started(update)
            elif kind == "message_created":
                await self._on_message(update)
            elif kind == "message_callback":
                await self._on_callback(update)
        except Exception:
            log.exception("update failed: %s", key)
            chat_id = _chat_id(update)
            if chat_id is not None:
                await self._safe_send(chat_id, FAILED)

    async def _on_started(self, update: dict) -> None:
        chat_id = _as_int(update.get("chat_id"))
        if chat_id is None:
            return
        if self._sessions.is_active(chat_id):
            await self._show_welcome(chat_id)
            return
        await self._ask_login(chat_id)

    async def drop_sessions(self) -> None:
        chats = self._sessions.reset()
        waiting = list(self._pending)
        self._pending.clear()
        self._intent.clear()
        self._busy.clear()
        self._seen.clear()
        targets = list(dict.fromkeys([*chats, *waiting]))
        log.info("sessions reset, chats=%s", len(targets))
        for chat_id in targets:
            await self._ask_login(chat_id, force=True)

    async def _on_message(self, update: dict) -> None:
        message = update.get("message")
        if not isinstance(message, dict):
            return
        sender = message.get("sender") or {}
        if isinstance(sender, dict) and sender.get("is_bot"):
            return
        if not _is_dialog(message):
            log.info("non-dialog message ignored")
            return
        chat_id = _chat_id(update)
        if chat_id is None:
            return

        query, problem = _extract_query(message)
        if problem == "voice_empty":
            await self._safe_send(chat_id, VOICE_EMPTY)
            return
        if query is None or not query.strip():
            await self._safe_send(chat_id, EMPTY_QUERY)
            return

        command = _command(query)
        if command == "help":
            await self._safe_send(chat_id, HELP, buttons=MAIN_KEYBOARD if self._sessions.is_active(chat_id) else None)
            return
        if command == "start":
            if self._sessions.is_active(chat_id):
                self._pending.pop(chat_id, None)
                self._intent.pop(chat_id, None)
                await self._show_welcome(chat_id)
            else:
                await self._ask_login(chat_id, force=True)
            return
        if isinstance(self._pending.get(chat_id), str) and not self._sessions.is_active(chat_id):
            await self._safe_send(chat_id, PASSWORD_KEYS)
            return

        token = self._sessions.token(chat_id)
        if token is None:
            await self._collect_secret(chat_id, query.strip(), _message_id(message))
            return

        await self._search(chat_id, query.strip(), token)

    async def _on_callback(self, update: dict) -> None:
        callback = update.get("callback") if isinstance(update.get("callback"), dict) else {}
        payload = callback.get("payload") if isinstance(callback.get("payload"), str) else ""
        callback_id = callback.get("callback_id") if isinstance(callback.get("callback_id"), str) else ""
        message = update.get("message") if isinstance(update.get("message"), dict) else {}
        if not _is_dialog(message):
            return
        chat_id = _chat_id(update)
        if chat_id is None:
            return
        if payload.startswith("pw"):
            if callback_id:
                await self._ack(callback_id, "•")
            await self._password_key(chat_id, payload)
            return
        if callback_id:
            await self._ack(callback_id, _callback_notice(payload))
        if payload == "help":
            await self._safe_send(chat_id, HELP, buttons=MAIN_KEYBOARD if self._sessions.is_active(chat_id) else None)
            return
        if not self._sessions.is_active(chat_id):
            await self._ask_login(chat_id)
            return
        if payload == "request":
            self._intent[chat_id] = "request"
            await self._safe_send(chat_id, REQUEST_PROMPT, buttons=MAIN_KEYBOARD)
            return
        if payload == "regions":
            self._intent[chat_id] = "regions"
            await self._safe_send(chat_id, REGIONS_PROMPT, buttons=MAIN_KEYBOARD)
            return
        if payload == "gost":
            self._intent[chat_id] = "gost"
            await self._safe_send(chat_id, GOST_PROMPT, buttons=MAIN_KEYBOARD)
            return
        if payload == "region:view":
            await self._safe_send(chat_id, showcase_wording(), buttons=showcase_keyboard())
            return
        if payload == "region:adapt":
            await self._safe_send(chat_id, showcase_adapted(), buttons=MAIN_KEYBOARD)
            return
        doc_id = _detail_id(payload)
        if doc_id is None:
            return
        token = self._sessions.token(chat_id)
        if token is None:
            await self._ask_login(chat_id)
            return
        await self._show_detail(chat_id, doc_id, token)

    async def _search(self, chat_id: int, query: str, token: str) -> None:
        if chat_id in self._busy:
            await self._safe_send(chat_id, BUSY)
            return
        intent = self._intent.get(chat_id) or "request"
        if intent == "gost":
            await self._safe_send(chat_id, answer_gost(query), buttons=MAIN_KEYBOARD)
            return
        if intent == "regions" and matches_showcase(query):
            await self._safe_send(chat_id, showcase_plaque(), buttons=showcase_keyboard())
            return
        self._busy.add(chat_id)
        try:
            try:
                reply = await self._archive.answer(query, token=token)
            except ArchiveError as exc:
                await self._safe_send(chat_id, _archive_error_text(exc))
                return
            await self._publish(chat_id, reply, token, region=intent == "regions")
        finally:
            self._busy.discard(chat_id)

    async def _show_detail(self, chat_id: int, doc_id: int, token: str) -> None:
        if chat_id in self._busy:
            await self._safe_send(chat_id, BUSY)
            return
        self._busy.add(chat_id)
        try:
            try:
                reply = await self._archive.answer(str(doc_id), token=token)
            except ArchiveError as exc:
                await self._safe_send(chat_id, _archive_error_text(exc))
                return
            if not reply.cards:
                await self._safe_send(chat_id, NOTHING, buttons=MAIN_KEYBOARD)
                return
            await self._safe_send(chat_id, _full_card(reply.cards[0]), buttons=MAIN_KEYBOARD)
        finally:
            self._busy.discard(chat_id)

    async def _show_welcome(self, chat_id: int) -> None:
        self._pending.pop(chat_id, None)
        self._intent.pop(chat_id, None)
        await self._safe_send(chat_id, WELCOME, buttons=MAIN_KEYBOARD)

    async def _ask_login(self, chat_id: int, *, force: bool = False) -> None:
        last = self._login_asked.get(chat_id)
        if not force and last is not None and time.monotonic() - last < 2:
            return
        self._clear_password(chat_id)
        self._pending[chat_id] = None
        sent = await self._safe_send(chat_id, LOGIN_PROMPT)
        if sent is not None:
            self._login_asked[chat_id] = time.monotonic()

    async def _collect_secret(self, chat_id: int, text: str, message_id: str | None) -> None:
        del message_id
        if chat_id not in self._pending:
            await self._ask_login(chat_id)
            return
        login = self._pending[chat_id]
        if login is None:
            if not text:
                await self._safe_send(chat_id, LOGIN_PROMPT)
                return
            await self._open_password(chat_id, text)
            return

    async def _open_password(self, chat_id: int, login: str) -> None:
        self._pending[chat_id] = login
        self._pw[chat_id] = ""
        self._pw_mode[chat_id] = "lat"
        self._pw_shift[chat_id] = False
        mid = await self._safe_send(chat_id, PASSWORD_PROMPT, buttons=_password_keyboard("lat", False))
        if mid:
            self._pw_mid[chat_id] = mid

    async def _password_key(self, chat_id: int, payload: str) -> None:
        login = self._pending.get(chat_id)
        if not isinstance(login, str):
            await self._ask_login(chat_id)
            return
        if payload == "pws":
            self._pw_shift[chat_id] = not self._pw_shift.get(chat_id, False)
            await self._show_password(chat_id)
            return
        if payload.startswith("pwm:"):
            mode = payload.split(":", 1)[1]
            if mode in {"lat", "cyr", "dig", "sym"}:
                self._pw_mode[chat_id] = mode
            await self._show_password(chat_id)
            return
        if payload == "pwc:del":
            self._pw[chat_id] = self._pw.get(chat_id, "")[:-1]
            await self._show_password(chat_id)
            return
        if payload == "pwc:ok":
            await self._submit_password(chat_id, login)
            return
        if payload.startswith("pwc:") and len(payload) == 5:
            current = self._pw.get(chat_id, "")
            if len(current) < 64:
                self._pw[chat_id] = current + payload[4]
            await self._show_password(chat_id)

    async def _submit_password(self, chat_id: int, login: str) -> None:
        password = self._pw.get(chat_id, "")
        if not password:
            await self._show_password(chat_id)
            return
        await self._show_password(chat_id, close=True)
        self._clear_password(chat_id)
        try:
            token = await self._archive.login(login, password)
        except ArchiveError as exc:
            self._pending[chat_id] = None
            await self._safe_send(chat_id, _archive_error_text(exc))
            await self._safe_send(chat_id, LOGIN_PROMPT)
            return
        self._sessions.authorize(chat_id, token)
        await self._show_welcome(chat_id)

    async def _show_password(self, chat_id: int, *, close: bool = False) -> None:
        mid = self._pw_mid.get(chat_id)
        if not mid:
            return
        secret = self._pw.get(chat_id, "")
        text = PASSWORD_PROMPT if not secret else f"{PASSWORD_PROMPT} {'•' * len(secret)}"
        if close:
            attachments: list | None = []
        else:
            attachments = [
                {
                    "type": "inline_keyboard",
                    "payload": {
                        "buttons": _password_keyboard(
                            self._pw_mode.get(chat_id, "lat"),
                            self._pw_shift.get(chat_id, False),
                        )
                    },
                }
            ]
        try:
            await self._max.edit_text(mid, text, attachments=attachments)
        except MaxApiError:
            log.exception("password line was not updated")

    def _clear_password(self, chat_id: int) -> None:
        self._pw.pop(chat_id, None)
        self._pw_mid.pop(chat_id, None)
        self._pw_mode.pop(chat_id, None)
        self._pw_shift.pop(chat_id, None)

    async def _publish(self, chat_id: int, reply: ArchiveReply, token: str, *, region: bool) -> None:
        if reply.mode == "checks":
            items = reply.checks
            if not items:
                await self._safe_send(chat_id, NOTHING, buttons=MAIN_KEYBOARD)
                return
            await self._safe_send(chat_id, _count_line(len(items), "проверка", "проверки", "проверок"))
            for index, item in enumerate(items):
                if index:
                    await self._pause()
                await self._safe_send(chat_id, _check_card(item), buttons=_detail_button(item.document_id))
            return
        if not reply.cards:
            await self._safe_send(chat_id, NOTHING, buttons=MAIN_KEYBOARD)
            return
        await self._safe_send(chat_id, _count_line(len(reply.cards), "документ", "документа", "документов"))
        for view in reply.cards:
            await self._pause()
            text = _region_hint(view) if region else _short_card(view)
            try:
                content = await self._archive.download_file(view.document.id, token=token)
            except ArchiveError as exc:
                await self._safe_send(chat_id, _archive_error_text(exc))
                content = None
            else:
                if content is None:
                    text += "\nФайл к карточке не приложен."
            await self._safe_send(chat_id, text, buttons=_detail_button(view.document.id))
            if content:
                await self._pause()
                await self._safe_file(chat_id, view.document.file_name, content)

    async def _safe_file(self, chat_id: int, filename: str, content: bytes) -> None:
        try:
            await self._max.send_file(chat_id, filename, content, filename)
        except MaxApiError:
            log.exception("file send failed chat=%s", chat_id)
            await self._safe_send(chat_id, "Файл нашёл, но мессенджер его не принял.")

    async def _safe_send(self, chat_id: int, text: str, buttons: list | None = None) -> str | None:
        try:
            return await self._max.send_text(chat_id, text, buttons=buttons)
        except MaxApiError:
            log.exception("send failed chat=%s", chat_id)
            return None

    async def _ack(self, callback_id: str, notification: str) -> None:
        try:
            await self._max.answer_callback(callback_id, notification)
        except MaxApiError:
            log.exception("callback answer failed")

    async def _pause(self) -> None:
        if self._reply_interval > 0:
            await asyncio.sleep(self._reply_interval)

    def _remember(self, key: str) -> None:
        self._seen[key] = None
        while len(self._seen) > _SEEN_LIMIT:
            self._seen.popitem(last=False)


def render_reply(reply: ArchiveReply) -> str:
    if reply.notice:
        return reply.notice
    if reply.mode == "checks":
        blocks = [_check_card(item) for item in reply.checks]
        title = _count_line(len(blocks), "проверка", "проверки", "проверок") if blocks else ""
    else:
        blocks = [_short_card(item) for item in reply.cards]
        title = _count_line(len(blocks), "документ", "документа", "документов") if blocks else ""
    if not blocks:
        return NOTHING
    return title + "\n\n" + "\n\n".join(blocks)


def _region_hint(view: DocumentView) -> str:
    region = view.document.header_authority or "в карточке не указан"
    lines = ["Похожая практика", f"Регион: {region}", view.document.file_name]
    note = _note(view.check)
    if note:
        lines.append(note)
    return "\n".join(lines)


def _short_card(view: DocumentView) -> str:
    document = view.document
    lines = [document.file_name]
    if document.pdf_page_count is not None:
        lines.append(f"Страниц: {document.pdf_page_count}")
    if document.status:
        lines.append(f"Статус: {_status(document.status)}")
    note = _note(view.check)
    if note:
        lines.append(note)
    return "\n".join(lines)


def _full_card(view: DocumentView) -> str:
    document = view.document
    lines = [document.file_name, f"Номер: {document.id}"]
    if document.pdf_page_count is not None:
        lines.append(f"Страниц: {document.pdf_page_count}")
    if document.status:
        lines.append(f"Статус: {_status(document.status)}")
    if document.reading_method:
        lines.append(f"Как попал в архив: {document.reading_method}")
    if document.created_at:
        lines.append(f"Дата: {document.created_at}")
    if document.act_type:
        lines.append(f"Тип акта: {document.act_type}")
    if document.header_authority:
        lines.append(f"Орган: {document.header_authority}")
    if document.header_check_note:
        lines.append(f"Шапка: {document.header_check_note}")
    if view.check is not None and view.check.summary:
        lines.append(view.check.summary)
    if view.check is not None:
        for finding in view.check.findings:
            lines.append(finding.message)
    return "\n".join(lines)


def _check_card(item: CheckCard) -> str:
    lines = [item.file_name or f"Документ {item.document_id}"]
    if item.status:
        lines.append(f"Статус: {_status(item.status)}")
    if item.summary:
        lines.append(item.summary)
    for finding in item.findings:
        lines.append(finding.message)
    return "\n".join(lines)


def _note(check: CheckCard | None) -> str | None:
    if check is None:
        return None
    if check.summary:
        return check.summary
    if check.findings:
        return check.findings[0].message
    return None


def _status(value: str) -> str:
    return {"review": "на проверке", "checked": "проверен"}.get(value, value)


def _count_line(count: int, one: str, few: str, many: str) -> str:
    return f"Нашёл {count} {_ru(count, one, few, many)}."


def _ru(count: int, one: str, few: str, many: str) -> str:
    tail = abs(count) % 100
    if 10 < tail < 20:
        return many
    tail = tail % 10
    if tail == 1:
        return one
    if 2 <= tail <= 4:
        return few
    return many


_LAT = "abcdefghijklmnopqrstuvwxyz"
_CYR = "абвгдеёжзийклмнопрстуфхцчшщъыьэюя"
_DIG = "1234567890"
_SYM = "!@#$%&*()-_=+.,:;?/\\'\"~^|<>`"


def _password_keyboard(mode: str, shift: bool) -> list:
    def key(label: str, payload: str) -> dict:
        return {"type": "callback", "text": label, "payload": payload}

    alphabet = {"lat": _LAT, "cyr": _CYR, "dig": _DIG, "sym": _SYM}.get(mode, _LAT)
    shown = alphabet.upper() if shift and mode not in {"dig", "sym"} else alphabet
    rows = []
    for start in range(0, len(shown), 7):
        part = shown[start : start + 7]
        rows.append([key(char, f"pwc:{char}") for char in part])
    rows.append([key("123", "pwm:dig"), key("abc", "pwm:lat"), key("абв", "pwm:cyr"), key("!@#", "pwm:sym")])
    rows.append([key("Aa", "pws"), key("⌫", "pwc:del")])
    rows.append([key("Готово", "pwc:ok")])
    return rows


def _detail_button(doc_id: int) -> list:
    return [[{"type": "callback", "text": "Подробнее", "payload": f"detail:{doc_id}"}]]


def _detail_id(payload: str) -> int | None:
    if not payload.startswith("detail:"):
        return None
    raw = payload.split(":", 1)[1]
    if raw.isdigit():
        return int(raw)
    return None


def _callback_notice(payload: str) -> str:
    if payload == "request":
        return "Запросить документ"
    if payload == "regions":
        return "Антидубль"
    if payload == "region:view":
        return "Формулировка"
    if payload == "region:adapt":
        return "Адаптировать"
    if payload == "gost":
        return "Помощник по ГОСТу"
    if payload == "help":
        return "Помощь"
    if payload.startswith("detail:"):
        return "Карточка"
    return "Линт"


def _split(text: str) -> list[str]:
    if len(text) <= _TEXT_LIMIT:
        return [text]
    parts: list[str] = []
    rest = text
    while rest:
        parts.append(rest[:_TEXT_LIMIT])
        rest = rest[_TEXT_LIMIT:]
    return parts


def _archive_error_text(exc: ArchiveError) -> str:
    if exc.kind == "timeout":
        return TIMEOUT
    if exc.kind == "bad_response":
        return BAD_RESPONSE
    if exc.kind == "unauthorized":
        return UNAUTHORIZED
    if exc.kind == "not_found":
        return exc.args[0] if exc.args else NOTHING
    return UNAVAILABLE


def _extract_query(message: dict) -> tuple[str | None, str | None]:
    body = message.get("body") if isinstance(message.get("body"), dict) else {}
    text = body.get("text") if isinstance(body.get("text"), str) else ""
    text = text.strip()
    attachments = body.get("attachments") if isinstance(body.get("attachments"), list) else []
    transcriptions: list[str] = []
    has_audio = False
    for item in attachments:
        if not isinstance(item, dict) or item.get("type") != "audio":
            continue
        has_audio = True
        transcription = item.get("transcription")
        if isinstance(transcription, str) and transcription.strip():
            transcriptions.append(transcription.strip())
    if text:
        return text, None
    if transcriptions:
        return " ".join(transcriptions), None
    if has_audio:
        return None, "voice_empty"
    return None, "empty"


def _message_id(message: dict) -> str | None:
    body = message.get("body") if isinstance(message.get("body"), dict) else {}
    mid = body.get("mid")
    return mid if isinstance(mid, str) and mid else None


def _command(text: str) -> str | None:
    token = text.strip().split(maxsplit=1)[0].lower()
    if "@" in token:
        token = token.split("@", 1)[0]
    if token in {"/start", "start"}:
        return "start"
    if token in {"/help", "help", "/помощь", "помощь"}:
        return "help"
    return None


def _is_dialog(message: dict) -> bool:
    recipient = message.get("recipient") if isinstance(message.get("recipient"), dict) else {}
    return recipient.get("chat_type") in (None, "dialog")


def _chat_id(update: dict) -> int | None:
    direct = _as_int(update.get("chat_id"))
    if direct is not None:
        return direct
    message = update.get("message")
    if not isinstance(message, dict):
        return None
    recipient = message.get("recipient") if isinstance(message.get("recipient"), dict) else {}
    return _as_int(recipient.get("chat_id"))


def _update_key(update: dict) -> str:
    kind = update.get("update_type")
    if kind == "message_callback":
        callback = update.get("callback") if isinstance(update.get("callback"), dict) else {}
        callback_id = callback.get("callback_id")
        if isinstance(callback_id, str) and callback_id:
            return f"cb:{callback_id}"
    if kind == "message_created":
        message = update.get("message") if isinstance(update.get("message"), dict) else {}
        body = message.get("body") if isinstance(message.get("body"), dict) else {}
        mid = body.get("mid")
        if isinstance(mid, str) and mid:
            return f"mid:{mid}"
    return f"{kind}:{update.get('chat_id')}:{update.get('timestamp')}"


def _as_int(value: object) -> int | None:
    if isinstance(value, bool) or value is None:
        return None
    if isinstance(value, int):
        return value
    if isinstance(value, str) and value.lstrip("-").isdigit():
        return int(value)
    return None
