from __future__ import annotations

import os
from dataclasses import dataclass
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent


def load_dotenv(path: Path | None = None) -> None:
    """Подхватывает .env, не перезаписывая уже заданные переменные."""
    env_path = path or ROOT / ".env"
    if not env_path.is_file():
        return
    for raw in env_path.read_text(encoding="utf-8").splitlines():
        line = raw.strip()
        if not line or line.startswith("#") or "=" not in line:
            continue
        key, value = line.split("=", 1)
        key = key.strip()
        value = value.strip().strip('"').strip("'")
        if key:
            os.environ.setdefault(key, value)


def _env(name: str, default: str | None = None) -> str | None:
    value = os.environ.get(name)
    if value is None or not value.strip():
        return default
    return value.strip()


@dataclass(frozen=True)
class Settings:
    max_bot_token: str
    updates_mode: str
    webhook_url: str | None
    webhook_secret: str | None
    webhook_host: str
    webhook_port: int
    root_ca_path: Path
    lint_api_base_url: str
    lint_api_token: str | None
    search_timeout: float
    search_limit: int
    marker_path: Path
    reply_interval: float
    reset_hours: float

    @classmethod
    def from_env(cls) -> Settings:
        mode = (_env("MAX_UPDATES_MODE", "polling") or "polling").lower()
        if mode not in {"polling", "webhook"}:
            raise ValueError("MAX_UPDATES_MODE должен быть polling или webhook")

        token = _env("MAX_BOT_TOKEN")
        if not token:
            raise ValueError("Задайте MAX_BOT_TOKEN — токен бота из кабинета MAX")

        secret = _env("MAX_WEBHOOK_SECRET")
        webhook_url = _env("MAX_WEBHOOK_URL")
        if mode == "webhook":
            if not webhook_url or not webhook_url.startswith("https://"):
                raise ValueError("В режиме webhook нужен MAX_WEBHOOK_URL, начинающийся с https://")
            if secret is None or not 5 <= len(secret) <= 256:
                raise ValueError("MAX_WEBHOOK_SECRET должен быть длиной от 5 до 256 символов")

        base = (_env("LINT_API_BASE_URL", "http://127.0.0.1:5000") or "").rstrip("/")
        timeout = _env("LINT_API_TIMEOUT") or _env("LINT_SEARCH_TIMEOUT") or "30"

        ca_raw = _env("MAX_ROOT_CA_PATH", str(ROOT / "certs" / "russian_trusted_root_ca.pem"))
        marker_raw = _env("MAX_MARKER_PATH", str(ROOT / "data" / "updates.marker"))
        return cls(
            max_bot_token=token,
            updates_mode=mode,
            webhook_url=webhook_url,
            webhook_secret=secret,
            webhook_host=_env("MAX_WEBHOOK_HOST", "0.0.0.0") or "0.0.0.0",
            webhook_port=int(_env("MAX_WEBHOOK_PORT", "8080") or "8080"),
            root_ca_path=Path(ca_raw or ""),
            lint_api_base_url=base,
            lint_api_token=_env("LINT_API_TOKEN"),
            search_timeout=float(timeout),
            search_limit=max(1, int(_env("LINT_SEARCH_LIMIT", "5") or "5")),
            marker_path=Path(marker_raw or ""),
            reply_interval=float(_env("MAX_REPLY_INTERVAL", "0.55") or "0.55"),
            reset_hours=float(_env("BOT_RESET_HOURS", "12") or "12"),
        )
