"""BeautifulSoup parser for external crop price pages.

The desktop analyst uses this module to turn a normal HTML market table into
quotes accepted by the FastAPI backend.  Parsing is intentionally forgiving:
unknown crops are reported, malformed rows are skipped, and only a completely
empty result raises an error.
"""

from __future__ import annotations

import re
from dataclasses import dataclass, field
from pathlib import Path
from typing import Any

from bs4 import BeautifulSoup

from crops import crop_id_from_name

SAMPLE_PATH = Path(__file__).resolve().parent / "data" / "market_sample.html"


class MarketParseError(ValueError):
    """Raised when a page contains no usable crop quotes."""


@dataclass
class ParseResult:
    source: str
    quotes: list[dict[str, Any]] = field(default_factory=list)
    skipped: list[str] = field(default_factory=list)

    def as_payload(self) -> dict[str, Any]:
        return {"source": self.source, "quotes": self.quotes}


def parse_price(text: str) -> float | None:
    cleaned = re.sub(r"[^\d,.\-]", "", text or "")
    if not cleaned or not re.search(r"\d", cleaned):
        return None

    if "," in cleaned and "." in cleaned:
        if cleaned.rfind(",") > cleaned.rfind("."):
            cleaned = cleaned.replace(".", "").replace(",", ".")
        else:
            cleaned = cleaned.replace(",", "")
    elif "," in cleaned:
        cleaned = cleaned.replace(",", ".")

    try:
        value = float(cleaned)
    except ValueError:
        return None
    return value if value > 0 else None


def _extract_source(soup: BeautifulSoup, fallback: str) -> str:
    table = soup.find("table")
    if table is not None:
        source = str(table.get("data-source", "")).strip()
        if source:
            return source[:80]
    return fallback[:80]


def parse_market_html(html: str, source: str = "local-html") -> ParseResult:
    if not isinstance(html, str) or not html.strip():
        raise MarketParseError("HTML пуст: нечего разбирать.")

    soup = BeautifulSoup(html, "html.parser")
    table = soup.find("table", id="market-table") or soup.find("table")
    rows = table.find_all("tr") if table is not None else soup.find_all("tr")
    if not rows:
        raise MarketParseError("В HTML не найдена таблица с котировками.")

    result = ParseResult(source=_extract_source(soup, source))
    by_crop: dict[str, dict[str, Any]] = {}

    for row in rows:
        cells = row.find_all(["td", "th"])
        if len(cells) < 2 or row.find("th") is not None:
            continue

        raw_crop = str(row.get("data-crop", "")).strip().lower()
        if not raw_crop:
            for cell in cells:
                raw_crop = str(cell.get("data-crop", "")).strip().lower()
                if raw_crop:
                    break

        crop = raw_crop if raw_crop else crop_id_from_name(cells[0].get_text(" ", strip=True))
        if not crop:
            label = cells[0].get_text(" ", strip=True)
            if label:
                result.skipped.append(label[:60])
            continue

        price_text = ""
        for cell in cells:
            if cell.has_attr("data-price"):
                price_text = str(cell.get("data-price", ""))
                break
        if not price_text:
            price_text = cells[1].get_text(" ", strip=True)

        price = parse_price(price_text)
        if price is None:
            result.skipped.append(cells[0].get_text(" ", strip=True)[:60] or crop)
            continue

        note = ""
        if len(cells) >= 3:
            note = cells[2].get_text(" ", strip=True)[:160]
        note = str(row.get("data-note", note))[:160]

        by_crop[crop] = {
            "crop": crop,
            "price_per_1000l": round(price, 2),
            "note": note,
        }

    result.quotes = list(by_crop.values())
    if not result.quotes:
        details = ", ".join(result.skipped[:5])
        suffix = f" Пропущено: {details}." if details else ""
        raise MarketParseError("Не удалось найти ни одной известной культуры с ценой." + suffix)
    return result


def parse_market_file(path: str | Path | None = None) -> ParseResult:
    target = Path(path) if path is not None else SAMPLE_PATH
    try:
        data = target.read_bytes()
    except OSError as exc:
        raise MarketParseError(f"Не удалось прочитать файл {target}: {exc}") from exc

    soup = BeautifulSoup(data, "html.parser")
    return parse_market_html(str(soup), source=target.name)
