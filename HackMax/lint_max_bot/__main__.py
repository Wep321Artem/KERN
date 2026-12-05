from __future__ import annotations

import logging
import os

import uvicorn

from lint_max_bot.config import Settings, load_dotenv


def main() -> None:
    load_dotenv()
    logging.basicConfig(
        level=os.environ.get("LOG_LEVEL", "INFO"),
        format="%(asctime)s %(levelname)s %(name)s %(message)s",
    )
    settings = Settings.from_env()
    uvicorn.run(
        "lint_max_bot.app:create_app",
        factory=True,
        host=settings.webhook_host,
        port=settings.webhook_port,
    )


if __name__ == "__main__":
    main()
