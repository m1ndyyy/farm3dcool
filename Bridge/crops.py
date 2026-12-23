"""Shared crop catalogue for the Farm3D online market bridge.

The Unity game keeps its crop definitions in
``Assets/Resources/Data/crops.json``.  The backend reads the same file so the
web service cannot drift away from the simulation.  A small fallback keeps the
API usable when the Unity project is copied without its data files.
"""

from __future__ import annotations

import json
from pathlib import Path
from typing import Any

BRIDGE_DIR = Path(__file__).resolve().parent
PROJECT_DIR = BRIDGE_DIR.parent
UNITY_CROPS_PATH = PROJECT_DIR / "Assets" / "Resources" / "Data" / "crops.json"

# Used only when the Unity catalogue cannot be read.
FALLBACK_CROPS: dict[str, dict[str, Any]] = {
    "wheat": {"name": "Пшеница", "price_per_1000l": 1011.0},
    "barley": {"name": "Ячмень", "price_per_1000l": 938.0},
    "canola": {"name": "Рапс", "price_per_1000l": 1808.0},
    "corn": {"name": "Кукуруза", "price_per_1000l": 1139.0},
    "grass": {"name": "Картофель", "price_per_1000l": 135.0},
}

NAME_TO_CROP = {
    "пшеница": "wheat",
    "пшеницу": "wheat",
    "ячмень": "barley",
    "рапс": "canola",
    "кукуруза": "corn",
    "кукурузу": "corn",
    "картофель": "grass",
    "картошка": "grass",
    "трава": "grass",
}


def _positive_float(value: Any) -> float | None:
    try:
        number = float(value)
    except (TypeError, ValueError):
        return None
    return number if number > 0 else None


def load_crop_catalog(path: Path | str | None = None) -> dict[str, dict[str, Any]]:
    """Return ``{crop_id: {"name": str, "price_per_1000l": float}}``.

    Reading errors are swallowed deliberately: the bridge is a companion tool
    and must not fail because the game data file is temporarily unavailable.
    """

    crop_path = Path(path) if path is not None else UNITY_CROPS_PATH
    try:
        with crop_path.open("r", encoding="utf-8") as stream:
            payload = json.load(stream)
    except (OSError, ValueError, TypeError):
        return {key: dict(value) for key, value in FALLBACK_CROPS.items()}

    result: dict[str, dict[str, Any]] = {}
    entries = payload.get("Crops") if isinstance(payload, dict) else None
    if isinstance(entries, list):
        for entry in entries:
            if not isinstance(entry, dict):
                continue
            crop_id = str(entry.get("Id", "")).strip().lower()
            price = _positive_float(entry.get("PricePer1000L"))
            if not crop_id or price is None:
                continue
            result[crop_id] = {
                "name": str(entry.get("DisplayName", crop_id)),
                "price_per_1000l": price,
            }

    return result or {key: dict(value) for key, value in FALLBACK_CROPS.items()}


def crop_id_from_name(name: str) -> str | None:
    """Map a Russian crop name from an external page to the game id."""

    normalized = " ".join(name.strip().lower().replace("ё", "е").split())
    if normalized in NAME_TO_CROP:
        return NAME_TO_CROP[normalized]
    for key, value in FALLBACK_CROPS.items():
        if normalized == str(value["name"]).lower():
            return key
    return None
