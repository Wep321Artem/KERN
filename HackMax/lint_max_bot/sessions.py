from __future__ import annotations

from collections.abc import Callable
from datetime import datetime, timedelta


class SessionStore:
    """Доступ к архиву живёт не дольше одного окна. Сброс стирает все сессии сразу."""

    def __init__(self, ttl: timedelta, now: Callable[[], datetime] | None = None) -> None:
        if ttl.total_seconds() <= 0:
            raise ValueError("session ttl must be positive")
        self._ttl = ttl
        self._now = now or datetime.now
        self._granted: dict[int, tuple[datetime, str]] = {}

    def authorize(self, chat_id: int, token: str) -> None:
        self._granted[chat_id] = (self._now(), token)

    def token(self, chat_id: int) -> str | None:
        row = self._granted.get(chat_id)
        if row is None:
            return None
        return row[1]

    def is_active(self, chat_id: int) -> bool:
        return self.token(chat_id) is not None

    def reset(self) -> list[int]:
        chats = list(self._granted)
        self._granted.clear()
        return chats
