from __future__ import annotations

import ssl
from pathlib import Path


def build_ssl_context(extra_ca: Path | None) -> ssl.SSLContext:
    """Системное хранилище плюс корневой сертификат Минцифры.

    Сертификат нужен только для platform-api2.max.ru. Остальные HTTPS-вызовы
    продолжают проверяться обычными доверенными центрами.
    """
    context = ssl.create_default_context()
    if extra_ca is not None and extra_ca.is_file():
        context.load_verify_locations(cafile=str(extra_ca))
    return context
