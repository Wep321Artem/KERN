from __future__ import annotations

import os

_CASE_NOM = "Смоленская область"
_CASE_GEN = "Смоленской области"
_ACT = "Постановление Правительства Смоленской области № 104 от 14.04.2024"
_TITLE = "Организация аппаратно-программного комплекса видеонаблюдения в рамках проекта «Умный город»"

_WORDING = (
    f"{_TITLE} на территории {_CASE_GEN} осуществляется уполномоченным органом {_CASE_GEN}. "
    "Комплекс обеспечивает наблюдение за местами проведения мероприятий и передачу сведений "
    "в единый контур субъекта."
)


def matches_showcase(query: str) -> bool:
    text = " ".join(query.lower().replace("ё", "е").split())
    if "умный город" not in text:
        return False
    return "видеонаблюд" in text or "мероприят" in text


def showcase_plaque() -> str:
    return (
        "💡 Практика других регионов\n"
        f"Похожее решение уже реализовано в {_CASE_NOM} ({_ACT}).\n"
        f"«{_TITLE}...»"
    )


def showcase_wording() -> str:
    return f"Формулировка\n{_CASE_NOM}, {_ACT}\n\n{_WORDING}"


def showcase_adapted() -> str:
    nominative, genitive = _home_region()
    text = _WORDING.replace(_CASE_GEN, genitive).replace(_CASE_NOM, nominative)
    return f"Готово. Субъект заменён: {_CASE_NOM} → {nominative}.\n\n{text}"


def showcase_keyboard() -> list:
    return [
        [{"type": "callback", "text": "Посмотреть формулировку", "payload": "region:view"}],
        [{"type": "callback", "text": "Адаптировать и вставить", "payload": "region:adapt"}],
    ]


def _home_region() -> tuple[str, str]:
    nominative = os.environ.get("LINT_HOME_REGION", "").strip() or "наш регион"
    genitive = os.environ.get("LINT_HOME_REGION_GEN", "").strip() or "нашего региона"
    return nominative, genitive
