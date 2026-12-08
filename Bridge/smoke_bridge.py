"""End-to-end smoke check for the running FastAPI bridge.

Start the server first (``run_server.bat``) and then run::

    .venv\\Scripts\\python.exe smoke_bridge.py

The script exercises the real HTTP surface, including malformed requests, and
prints ``FARM3D_BRIDGE_OK`` only when every component agrees.
"""

from __future__ import annotations

import argparse
import sys
import time
from pathlib import Path

import requests

from market_parser import SAMPLE_PATH, parse_market_file

BRIDGE_DIR = Path(__file__).resolve().parent


def wait_for_server(session: requests.Session, base_url: str) -> dict:
    last_error: Exception | None = None
    for _ in range(30):
        try:
            response = session.get(base_url + "/api/health", timeout=1.5)
            if response.status_code == 200:
                return response.json()
            last_error = RuntimeError(f"HTTP {response.status_code}")
        except requests.RequestException as exc:
            last_error = exc
        time.sleep(0.3)
    raise RuntimeError(f"Сервер не поднялся: {last_error}")


def expect(condition: bool, message: str) -> None:
    if not condition:
        raise AssertionError(message)


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--url", default="http://127.0.0.1:8765")
    args = parser.parse_args(argv)
    base_url = args.url.rstrip("/")

    session = requests.Session()
    try:
        health = wait_for_server(session, base_url)
        expect(health.get("database") == "connected", "health database is not connected")

        home = session.get(base_url + "/", timeout=5)
        expect(home.status_code == 200 and "Online Market Hub" in home.text, "home page failed")

        parsed = parse_market_file(SAMPLE_PATH)
        expect(len(parsed.quotes) == 5, "parser did not return five crops")
        quotes_response = session.post(
            base_url + "/api/market/quotes",
            json=parsed.as_payload(),
            timeout=5,
        )
        expect(quotes_response.status_code == 201, quotes_response.text)
        expect(quotes_response.json().get("accepted") == 5, "quotes were not accepted")

        for crop, liters, value, day in (
            ("wheat", 1800.0, 2010, 11),
            ("barley", 950.0, 910, 11),
            ("canola", 420.0, 790, 12),
        ):
            sale = session.post(
                base_url + "/api/sales",
                json={
                    "crop": crop,
                    "liters": liters,
                    "value_rub": value,
                    "game_day": day,
                    "farm": "Bridge Smoke",
                },
                timeout=5,
            )
            expect(sale.status_code == 201, sale.text)

        adjustments = session.get(base_url + "/api/market/adjustments", timeout=5)
        expect(adjustments.status_code == 200, adjustments.text)
        entries = {item["crop"]: item for item in adjustments.json().get("crops", [])}
        expect(set(entries) == {"wheat", "barley", "canola", "corn", "grass"},
               "adjustments do not cover all parsed crops")
        expect(0.80 <= entries["wheat"]["multiplier"] <= 1.25,
               "wheat multiplier outside clamp")

        summary = session.get(base_url + "/api/analytics/summary", timeout=5)
        expect(summary.status_code == 200, summary.text)
        summary_payload = summary.json()
        expect(summary_payload.get("sales_count", 0) >= 3, "summary lost sales")
        expect(summary_payload.get("total_revenue", 0) >= 3710, "summary revenue is wrong")

        invalid = session.post(
            base_url + "/api/sales",
            json={"crop": "", "liters": -1, "value_rub": -1, "game_day": 0},
            timeout=5,
        )
        expect(invalid.status_code == 422, "invalid sale was not rejected")
        expect(invalid.json().get("error") == "validation_error",
               "invalid sale error is not structured")

        unknown_quote = session.post(
            base_url + "/api/market/quotes",
            json={"source": "smoke", "quotes": [{"crop": "oats", "price_per_1000l": 900}]},
            timeout=5,
        )
        expect(unknown_quote.status_code == 422, "unknown crop quote was not rejected")
        expect(session.get(base_url + "/api/health", timeout=5).status_code == 200,
               "server died after a rejected request")

        print(
            "FARM3D_BRIDGE_OK"
            f" quotes={len(parsed.quotes)}"
            f" sales={summary_payload.get('sales_count')}"
            f" revenue={summary_payload.get('total_revenue')}"
            f" adjustments={len(entries)}"
            f" db={health.get('database')}"
        )
        return 0
    except Exception as exc:
        print("FARM3D_BRIDGE_FAIL " + str(exc), file=sys.stderr)
        return 1


if __name__ == "__main__":
    raise SystemExit(main())
