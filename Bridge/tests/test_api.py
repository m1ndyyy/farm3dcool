from __future__ import annotations

import sys
from pathlib import Path

from fastapi.testclient import TestClient

BRIDGE_DIR = Path(__file__).resolve().parents[1]
if str(BRIDGE_DIR) not in sys.path:
    sys.path.insert(0, str(BRIDGE_DIR))

from api import create_app  # noqa: E402


def make_client(tmp_path: Path) -> TestClient:
    app = create_app(tmp_path / "test_farm3d.db")
    return TestClient(app, raise_server_exceptions=False)


def test_health_and_home(tmp_path: Path) -> None:
    with make_client(tmp_path) as client:
        health = client.get("/api/health")
        assert health.status_code == 200
        assert health.json()["database"] == "connected"

        home = client.get("/")
        assert home.status_code == 200
        assert "Online Market Hub" in home.text


def test_sale_roundtrip_and_summary(tmp_path: Path) -> None:
    with make_client(tmp_path) as client:
        sale = client.post(
            "/api/sales",
            json={
                "crop": " Wheat ",
                "liters": 1250.5,
                "value_rub": 1300,
                "game_day": 7,
                "farm": "Smoke Farm",
            },
        )
        assert sale.status_code == 201, sale.text
        assert sale.json()["sale"]["crop"] == "wheat"

        summary = client.get("/api/analytics/summary")
        assert summary.status_code == 200
        payload = summary.json()
        assert payload["sales_count"] == 1
        assert payload["total_liters"] == 1250.5
        assert payload["total_revenue"] == 1300
        assert payload["by_crop"][0]["crop"] == "wheat"

        sales = client.get("/api/sales")
        assert sales.status_code == 200
        assert len(sales.json()["sales"]) == 1


def test_invalid_sale_is_structured_json(tmp_path: Path) -> None:
    with make_client(tmp_path) as client:
        response = client.post(
            "/api/sales",
            json={"crop": "", "liters": -5, "value_rub": -1, "game_day": 0},
        )
        assert response.status_code == 422
        payload = response.json()
        assert payload["ok"] is False
        assert payload["error"] == "validation_error"
        assert isinstance(payload["details"], list)


def test_malformed_json_does_not_crash_server(tmp_path: Path) -> None:
    with make_client(tmp_path) as client:
        response = client.post(
            "/api/sales",
            content="{this is not json",
            headers={"Content-Type": "application/json"},
        )
        assert response.status_code == 422
        assert response.json()["error"] == "validation_error"
        assert client.get("/api/health").status_code == 200


def test_quotes_create_adjustments(tmp_path: Path) -> None:
    with make_client(tmp_path) as client:
        response = client.post(
            "/api/market/quotes",
            json={
                "source": "pytest",
                "quotes": [
                    {"crop": "wheat", "price_per_1000l": 1112.1, "note": "lot 1"},
                    {"crop": "corn", "price_per_1000l": 900.0},
                    {"crop": "oats", "price_per_1000l": 870.0},
                ],
            },
        )
        assert response.status_code == 201, response.text
        payload = response.json()
        assert payload["accepted"] == 2
        assert payload["skipped"] == ["oats"]

        adjustments = client.get("/api/market/adjustments")
        assert adjustments.status_code == 200
        crops = {item["crop"]: item for item in adjustments.json()["crops"]}
        assert set(crops) == {"wheat", "corn"}
        assert 0.80 <= crops["wheat"]["multiplier"] <= 1.25
        assert crops["corn"]["multiplier"] == 0.80


def test_only_unknown_quotes_return_error(tmp_path: Path) -> None:
    with make_client(tmp_path) as client:
        response = client.post(
            "/api/market/quotes",
            json={
                "source": "pytest",
                "quotes": [{"crop": "oats", "price_per_1000l": 870.0}],
            },
        )
        assert response.status_code == 422
        assert response.json()["ok"] is False
        assert client.get("/api/health").status_code == 200


def test_missing_route_is_structured(tmp_path: Path) -> None:
    with make_client(tmp_path) as client:
        response = client.get("/api/does-not-exist")
        assert response.status_code == 404
        assert response.json()["error"] == "http_error"
