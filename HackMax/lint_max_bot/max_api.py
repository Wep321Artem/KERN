from __future__ import annotations

import asyncio
import logging
from dataclasses import dataclass

import httpx

log = logging.getLogger(__name__)

API_BASE = "https://platform-api2.max.ru"


class MaxApiError(Exception):
    def __init__(self, status: int, code: str | None, message: str) -> None:
        super().__init__(message)
        self.status = status
        self.code = code


@dataclass(frozen=True)
class UpdatePage:
    updates: list[dict]
    marker: int | None


class MaxApi:
    def __init__(self, client: httpx.AsyncClient, token: str) -> None:
        self._client = client
        self._headers = {"Authorization": token}

    async def get_me(self) -> dict:
        data = await self._request("GET", "/me")
        return data if isinstance(data, dict) else {}

    async def set_commands(self, commands: list[dict]) -> None:
        await self._request("PATCH", "/me/commands", json={"commands": commands})

    async def list_subscriptions(self) -> list[dict]:
        data = await self._request("GET", "/subscriptions")
        if isinstance(data, list):
            return [item for item in data if isinstance(item, dict)]
        if isinstance(data, dict):
            raw = data.get("subscriptions") or []
            if isinstance(raw, list):
                return [item for item in raw if isinstance(item, dict)]
        return []

    async def subscribe(self, url: str, secret: str, update_types: list[str]) -> None:
        await self._request(
            "POST",
            "/subscriptions",
            json={"url": url, "secret": secret, "update_types": update_types},
        )

    async def get_updates(
        self,
        *,
        marker: int | None,
        timeout: int,
        types: list[str],
        limit: int = 100,
    ) -> UpdatePage:
        params: dict[str, object] = {
            "limit": limit,
            "timeout": timeout,
            "types": ",".join(types),
        }
        if marker is not None:
            params["marker"] = marker
        data = await self._request(
            "GET",
            "/updates",
            params=params,
            timeout=httpx.Timeout(connect=10, read=timeout + 15, write=10, pool=10),
        )
        updates = data.get("updates") if isinstance(data, dict) else None
        next_marker = data.get("marker") if isinstance(data, dict) else None
        page = [item for item in updates if isinstance(item, dict)] if isinstance(updates, list) else []
        return UpdatePage(updates=page, marker=next_marker if isinstance(next_marker, int) else marker)

    async def typing(self, chat_id: int) -> None:
        try:
            await self._request(
                "POST",
                f"/chats/{chat_id}/actions",
                json={"action": "typing_on"},
            )
        except MaxApiError as exc:
            log.debug("typing_on chat=%s skipped: %s", chat_id, exc)

    async def send_text(self, chat_id: int, text: str, buttons: list | None = None) -> str | None:
        body: dict = {"text": text, "notify": True}
        if buttons:
            body["attachments"] = [{"type": "inline_keyboard", "payload": {"buttons": buttons}}]
        data = await self._request(
            "POST",
            "/messages",
            params={"chat_id": chat_id, "disable_link_preview": True},
            json=body,
        )
        return _message_id(data)

    async def answer_callback(self, callback_id: str, notification: str) -> None:
        await self._request(
            "POST",
            "/answers",
            params={"callback_id": callback_id},
            json={"notification": notification},
        )

    async def edit_text(self, message_id: str, text: str, attachments: list | None = None) -> None:
        body: dict = {"text": text}
        if attachments is not None:
            body["attachments"] = attachments
        await self._request("PUT", "/messages", params={"message_id": message_id}, json=body)

    async def delete_message(self, message_id: str) -> None:
        await self._request("DELETE", "/messages", params={"message_id": message_id})

    async def send_file(self, chat_id: int, filename: str, content: bytes, text: str) -> str | None:
        meta = await self._request("POST", "/uploads", params={"type": "file"})
        url = meta.get("url") if isinstance(meta, dict) else None
        if not isinstance(url, str) or not url.startswith("https://"):
            raise MaxApiError(200, None, "MAX не вернул адрес загрузки файла")
        uploaded = await self._client.post(
            url,
            files={"data": (_safe_filename(filename), content, "application/octet-stream")},
            headers=self._headers,
            timeout=httpx.Timeout(connect=10, read=120, write=120, pool=10),
        )
        if uploaded.status_code >= 400:
            raise MaxApiError(uploaded.status_code, None, "MAX не принял файл")
        try:
            payload = uploaded.json()
        except ValueError as exc:
            raise MaxApiError(uploaded.status_code, None, "MAX не вернул токен файла") from exc
        media_token = payload.get("token") if isinstance(payload, dict) else None
        if not isinstance(media_token, str) or not media_token:
            raise MaxApiError(uploaded.status_code, None, "MAX не вернул токен файла")
        body = {
            "text": text,
            "notify": True,
            "attachments": [{"type": "file", "payload": {"token": media_token}}],
        }
        await asyncio.sleep(0.4)
        for attempt in range(3):
            try:
                data = await self._request(
                    "POST",
                    "/messages",
                    params={"chat_id": chat_id, "disable_link_preview": True},
                    json=body,
                )
                return _message_id(data)
            except MaxApiError as exc:
                if exc.code != "attachment.not.ready" or attempt == 2:
                    raise
                await asyncio.sleep(attempt + 1)
        return None

    async def _request(
        self,
        method: str,
        path: str,
        *,
        params: dict | None = None,
        json: dict | None = None,
        timeout: httpx.Timeout | float | None = None,
    ) -> dict:
        attempt = 0
        while True:
            response = await self._client.request(
                method,
                API_BASE + path,
                params=params,
                json=json,
                headers=self._headers,
                timeout=timeout,
            )
            if response.status_code == 429 and attempt < 2:
                attempt += 1
                await asyncio.sleep(attempt)
                continue
            break
        return _parse_response(response)


def _parse_response(response: httpx.Response) -> dict:
    body: object
    try:
        body = response.json()
    except ValueError:
        body = None
    if response.status_code >= 400:
        code, message = _error_fields(body, response.status_code)
        raise MaxApiError(response.status_code, code, message)
    if isinstance(body, dict) and body.get("success") is False:
        code, message = _error_fields(body, response.status_code)
        raise MaxApiError(response.status_code, code, message)
    return body if isinstance(body, dict) else {}


def _message_id(data: dict) -> str | None:
    message = data.get("message")
    if not isinstance(message, dict):
        return None
    body = message.get("body")
    if not isinstance(body, dict):
        return None
    mid = body.get("mid")
    return mid if isinstance(mid, str) and mid else None


def _safe_filename(filename: str) -> str:
    name = filename.replace("\\", "/").split("/")[-1].replace("\x00", "").strip()
    if not name:
        name = "document.pdf"
    return name[:200]


def _error_fields(body: object, status: int) -> tuple[str | None, str]:
    if isinstance(body, dict):
        code = body.get("code") if isinstance(body.get("code"), str) else None
        message = body.get("message") if isinstance(body.get("message"), str) else None
        return code, message or f"MAX API {status}"
    return None, f"MAX API {status}"
