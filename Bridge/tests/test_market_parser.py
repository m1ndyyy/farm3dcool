from __future__ import annotations

import sys
from pathlib import Path

import pytest

BRIDGE_DIR = Path(__file__).resolve().parents[1]
if str(BRIDGE_DIR) not in sys.path:
    sys.path.insert(0, str(BRIDGE_DIR))

from market_parser import (  # noqa: E402
    SAMPLE_PATH,
    MarketParseError,
    parse_market_file,
    parse_market_html,
    parse_price,
)


def test_sample_page_returns_five_supported_crops() -> None:
    result = parse_market_file(SAMPLE_PATH)
    crops = {quote["crop"] for quote in result.quotes}
    assert crops == {"wheat", "barley", "canola", "corn", "grass"}
    assert len(result.quotes) == 5
    assert result.source == "agro-obzor-demo"
    assert result.quotes[0]["price_per_1000l"] == 1085.0


def test_unknown_and_broken_rows_are_reported_not_fatal() -> None:
    result = parse_market_file(SAMPLE_PATH)
    joined = " | ".join(result.skipped)
    assert "Овёс" in joined
    assert "Рожь" in joined


@pytest.mark.parametrize(
    ("text", "expected"),
    [
        ("1 085", 1085.0),
        ("1 085,50", 1085.5),
        ("1,085.50", 1085.5),
        ("960,00", 960.0),
        ("1825 руб.", 1825.0),
        ("—", None),
        ("", None),
    ],
)
def test_price_formats(text: str, expected: float | None) -> None:
    assert parse_price(text) == expected


def test_empty_html_raises_clear_error() -> None:
    with pytest.raises(MarketParseError):
        parse_market_html("<html><body><p>Нет таблицы</p></body></html>")


def test_crop_name_mapping_is_case_insensitive() -> None:
    html = """
    <table id="market-table" data-source="manual">
      <tr><th>Культура</th><th>Цена</th></tr>
      <tr><td>  ПШЕНИЦА </td><td>1 100</td></tr>
    </table>
    """
    result = parse_market_html(html)
    assert result.quotes[0]["crop"] == "wheat"
    assert result.quotes[0]["price_per_1000l"] == 1100.0
    assert result.source == "manual"
