from __future__ import annotations

import asyncio
import hmac
import logging
from contextlib import asynccontextmanager
from pathlib import Path

import httpx
from fastapi import FastAPI, Request
from fastapi.responses import Response

from lint_max_bot.config import Settings
from lint_max_bot.handler import LintBot
from lint_max_bot.max_api import MaxApi
from lint_max_bot.archive_api import ArchiveApi
from lint_max_bot.tls import build_ssl_context

log = logging.getLogger(__name__)

UPDATE_TYPES = ["message_created", "bot_started", "message_callback"]


def build_app(bot: LintBot, webhook_secret: str | None, lifespan=None) -> FastAPI:
    app = FastAPI(
        title="Линт MAX",
        docs_url=None,
        redoc_url=None,
        lifespan=lifespan,
        # Встроенная телеметрия FastAPI ломается на части сборок OpenTelemetry.
        # Боту она не нужна.
        telemetry={"tracing": False, "metrics": False, "logs": False},
    )
    app.state.bot = bot
    app.state.webhook_secret = webhook_secret
    app.state.tasks = set()
    app.state.bot_name = "lint"

    @app.get("/health")
    async def health() -> dict:
        return {"status": "ok", "bot": app.state.bot_name}

    @app.post("/webhook")
    async def webhook(request: Request) -> Response:
        secret = app.state.webhook_secret
        got = request.headers.get("x-max-bot-api-secret", "")
        if not secret or not hmac.compare_digest(got.encode(), secret.encode()):
            return Response(status_code=401)
        try:
            payload = await request.json()
        except Exception:
            log.warning("webhook body is not json")
            return Response(status_code=200)
        if not isinstance(payload, dict):
            return Response(status_code=200)
        _spawn(app, app.state.bot.handle(payload))
        return Response(status_code=200)

    return app


def create_app() -> FastAPI:
    settings = Settings.from_env()

    @asynccontextmanager
    async def lifespan(app: FastAPI):
        ssl_context = build_ssl_context(settings.root_ca_path)
        if not settings.root_ca_path.is_file():
            log.warning(
                "Корневой сертификат Минцифры не найден: %s. Вызовы platform-api2.max.ru могут не пройти проверку TLS.",
                settings.root_ca_path,
            )
        timeout = httpx.Timeout(connect=10, read=30, write=10, pool=10)
        async with httpx.AsyncClient(verify=ssl_context, timeout=timeout) as max_http, httpx.AsyncClient(
            verify=ssl_context, timeout=timeout
        ) as lint_http:
            max_api = MaxApi(max_http, settings.max_bot_token)
            archive_api = ArchiveApi(
                lint_http,
                settings.lint_api_base_url,
                token=settings.lint_api_token,
                timeout=settings.search_timeout,
                limit=settings.search_limit,
            )
            bot = LintBot(
                max_api,
                archive_api,
                reply_interval=settings.reply_interval,
            )
            app.state.bot = bot
            me = await max_api.get_me()
            app.state.bot_name = me.get("username") or me.get("name") or "lint"
            log.info("bot online: %s (%s)", app.state.bot_name, me.get("user_id"))
            stop = asyncio.Event()
            poll_task: asyncio.Task | None = None
            if settings.updates_mode == "webhook":
                await max_api.subscribe(
                    settings.webhook_url or "",
                    settings.webhook_secret or "",
                    UPDATE_TYPES,
                )
                log.info("webhook subscribed: %s", settings.webhook_url)
            else:
                subscriptions = await max_api.list_subscriptions()
                if subscriptions:
                    urls = [item.get("url") for item in subscriptions]
                    log.warning(
                        "У бота уже есть webhook-подписки %s. Long polling события не получит, пока подписка активна.",
                        urls,
                    )
                poll_task = asyncio.create_task(
                    poll_forever(max_api, bot, settings.marker_path, stop)
                )
            try:
                yield
            finally:
                stop.set()
                if poll_task is not None:
                    poll_task.cancel()
                    await asyncio.gather(poll_task, return_exceptions=True)

    return build_app(_UnreadyBot(), settings.webhook_secret, lifespan=lifespan)


class _UnreadyBot:
    async def handle(self, update: dict) -> None:
        log.warning("update arrived before the bot finished starting: %s", update.get("update_type"))


def _spawn(app: FastAPI, coro) -> None:
    task = asyncio.create_task(coro)
    app.state.tasks.add(task)
    task.add_done_callback(app.state.tasks.discard)


async def poll_forever(max_api: MaxApi, bot: LintBot, marker_path: Path, stop: asyncio.Event) -> None:
    marker = _read_marker(marker_path)
    while not stop.is_set():
        try:
            page = await max_api.get_updates(marker=marker, timeout=30, types=UPDATE_TYPES)
        except asyncio.CancelledError:
            raise
        except Exception:
            log.exception("long poll failed")
            try:
                await asyncio.wait_for(stop.wait(), timeout=1)
            except asyncio.TimeoutError:
                pass
            continue
        for update in page.updates:
            if stop.is_set():
                return
            try:
                await bot.handle(update)
            except Exception:
                log.exception("update failed during polling")
        if page.marker is not None and page.marker != marker:
            marker = page.marker
            _write_marker(marker_path, marker)
        await asyncio.sleep(0.3)


def _read_marker(path: Path) -> int | None:
    try:
        raw = path.read_text(encoding="ascii").strip()
    except FileNotFoundError:
        return None
    if not raw:
        return None
    return int(raw)


def _write_marker(path: Path, marker: int) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    tmp = path.with_suffix(path.suffix + ".tmp")
    tmp.write_text(str(marker), encoding="ascii")
    tmp.replace(path)

