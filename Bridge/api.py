"""FastAPI online market hub for Farm3D.

The service is the middle component of the project:

* the Unity game posts completed crop sales and asks for market adjustments;
* the desktop analyst parses an external price page and posts quotes here;
* SQLite keeps both streams so the desktop can draw a combined picture.

All request validation errors are returned as structured JSON instead of a
Python traceback, and database failures become a 503 the clients can retry.
"""

from __future__ import annotations

import logging
import sqlite3
from contextlib import asynccontextmanager
from pathlib import Path
from typing import Any

from fastapi import FastAPI, HTTPException, Query, Request
from fastapi.encoders import jsonable_encoder
from fastapi.exceptions import RequestValidationError
from fastapi.middleware.cors import CORSMiddleware
from fastapi.responses import HTMLResponse, JSONResponse
from pydantic import BaseModel, ConfigDict, Field, field_validator
from starlette.exceptions import HTTPException as StarletteHTTPException

import database
from crops import load_crop_catalog

LOGGER = logging.getLogger("farm3d.bridge")

MAX_QUOTE_PRICE = 1_000_000.0
MIN_MULTIPLIER = 0.80
MAX_MULTIPLIER = 1.25


class SaleRequest(BaseModel):
    model_config = ConfigDict(str_strip_whitespace=True, extra="ignore")

    crop: str = Field(min_length=1, max_length=32)
    liters: float = Field(gt=0.0, le=1_000_000.0)
    value_rub: int = Field(ge=0, le=1_000_000_000)
    game_day: int = Field(ge=1, le=100_000)
    farm: str = Field(default="Farm3D", max_length=64)

    @field_validator("crop")
    @classmethod
    def normalize_crop(cls, value: str) -> str:
        return value.strip().lower()


class QuoteItem(BaseModel):
    model_config = ConfigDict(str_strip_whitespace=True, extra="ignore")

    crop: str = Field(min_length=1, max_length=32)
    price_per_1000l: float = Field(gt=0.0, le=MAX_QUOTE_PRICE)
    note: str = Field(default="", max_length=160)

    @field_validator("crop")
    @classmethod
    def normalize_crop(cls, value: str) -> str:
        return value.strip().lower()


class QuotesRequest(BaseModel):
    model_config = ConfigDict(str_strip_whitespace=True, extra="ignore")

    source: str = Field(default="desktop", min_length=1, max_length=80)
    quotes: list[QuoteItem] = Field(min_length=1, max_length=50)


def _db_path(request: Request) -> str | Path:
    return request.app.state.db_path


def _crops(request: Request) -> dict[str, dict[str, Any]]:
    return request.app.state.crops


def build_adjustments(
    db_path: str | Path,
    crops: dict[str, dict[str, Any]],
) -> dict[str, Any]:
    entries: list[dict[str, Any]] = []
    for quote in database.latest_quotes(db_path):
        crop = str(quote.get("crop", ""))
        catalog = crops.get(crop)
        if catalog is None:
            continue
        base_price = float(catalog["price_per_1000l"])
        if base_price <= 0:
            continue
        multiplier = float(quote["price_per_1000l"]) / base_price
        multiplier = max(MIN_MULTIPLIER, min(MAX_MULTIPLIER, multiplier))
        entries.append(
            {
                "crop": crop,
                "multiplier": round(multiplier, 4),
                "base_price_per_1000l": round(base_price, 2),
                "quote_price_per_1000l": round(float(quote["price_per_1000l"]), 2),
                "source": str(quote.get("source", "")),
                "updated_at": str(quote.get("created_at", "")),
            }
        )

    return {
        "ok": True,
        "online": True,
        "crops": entries,
    }


def create_app(db_path: str | Path | None = None) -> FastAPI:
    resolved_db = database.resolve_db_path(db_path)

    @asynccontextmanager
    async def lifespan(app: FastAPI):
        database.init_db(resolved_db)
        app.state.db_path = resolved_db
        app.state.crops = load_crop_catalog()
        LOGGER.info("Farm3D bridge database: %s", resolved_db)
        yield

    app = FastAPI(
        title="Farm3D Online Market Hub",
        description="Sales telemetry and external price bridge for the Farm3D prototype.",
        version="1.0.0",
        lifespan=lifespan,
    )
    app.add_middleware(
        CORSMiddleware,
        allow_origins=["*"],
        allow_methods=["GET", "POST"],
        allow_headers=["*"],
    )

    @app.exception_handler(RequestValidationError)
    async def validation_error(_: Request, exc: RequestValidationError) -> JSONResponse:
        return JSONResponse(
            status_code=422,
            content={
                "ok": False,
                "error": "validation_error",
                "details": jsonable_encoder(exc.errors()),
            },
        )

    @app.exception_handler(StarletteHTTPException)
    async def http_error(_: Request, exc: StarletteHTTPException) -> JSONResponse:
        return JSONResponse(
            status_code=exc.status_code,
            content={"ok": False, "error": "http_error", "detail": str(exc.detail)},
        )

    @app.exception_handler(sqlite3.Error)
    async def database_error(_: Request, exc: sqlite3.Error) -> JSONResponse:
        LOGGER.exception("SQLite failure: %s", exc)
        return JSONResponse(
            status_code=503,
            content={
                "ok": False,
                "error": "database_unavailable",
                "detail": "База данных временно недоступна. Повторите запрос.",
            },
        )

    @app.exception_handler(Exception)
    async def unexpected_error(_: Request, exc: Exception) -> JSONResponse:
        LOGGER.exception("Unhandled bridge error: %s", exc)
        return JSONResponse(
            status_code=500,
            content={
                "ok": False,
                "error": "internal_error",
                "detail": "Внутренняя ошибка сервиса. Подробности записаны в журнал.",
            },
        )

    @app.get("/", response_class=HTMLResponse)
    def home() -> str:
        return HOME_PAGE

    @app.get("/api/health")
    def health(request: Request) -> dict[str, Any]:
        try:
            stats = database.database_stats(_db_path(request))
        except sqlite3.Error:
            raise
        return {
            "ok": True,
            "status": "ok",
            "version": "1.0.0",
            "database": "connected",
            "sales": stats["sales"],
            "crops": len(_crops(request)),
        }

    @app.post("/api/sales", status_code=201)
    def create_sale(payload: SaleRequest, request: Request) -> dict[str, Any]:
        sale = database.insert_sale(
            _db_path(request),
            game_day=payload.game_day,
            crop=payload.crop,
            liters=payload.liters,
            value_rub=payload.value_rub,
            farm=payload.farm,
        )
        return {"ok": True, "sale": sale}

    @app.get("/api/sales")
    def get_sales(
        request: Request,
        limit: int = Query(default=50, ge=1, le=500),
        offset: int = Query(default=0, ge=0, le=1_000_000),
    ) -> dict[str, Any]:
        return {
            "ok": True,
            "sales": database.list_sales(_db_path(request), limit=limit, offset=offset),
            "limit": limit,
            "offset": offset,
        }

    @app.post("/api/market/quotes", status_code=201)
    def create_quotes(payload: QuotesRequest, request: Request) -> dict[str, Any]:
        crops = _crops(request)
        accepted: dict[str, dict[str, Any]] = {}
        skipped: list[str] = []
        for quote in payload.quotes:
            if quote.crop not in crops:
                skipped.append(quote.crop)
                continue
            accepted[quote.crop] = {
                "crop": quote.crop,
                "price_per_1000l": quote.price_per_1000l,
                "note": quote.note,
            }

        if not accepted:
            raise HTTPException(
                status_code=422,
                detail="Ни одна котировка не относится к культурам Farm3D.",
            )

        inserted = database.insert_quotes(
            _db_path(request),
            source=payload.source,
            quotes=list(accepted.values()),
        )
        adjustments = build_adjustments(_db_path(request), crops)
        return {
            "ok": True,
            "accepted": inserted,
            "skipped": skipped,
            "adjustments": adjustments["crops"],
        }

    @app.get("/api/market/quotes")
    def get_quotes(request: Request) -> dict[str, Any]:
        return {
            "ok": True,
            "quotes": database.latest_quotes(_db_path(request)),
        }

    @app.get("/api/market/adjustments")
    def get_adjustments(request: Request) -> dict[str, Any]:
        return build_adjustments(_db_path(request), _crops(request))

    @app.get("/api/analytics/summary")
    def analytics(request: Request) -> dict[str, Any]:
        payload = database.summary(_db_path(request))
        payload["ok"] = True
        payload["market"] = build_adjustments(_db_path(request), _crops(request))["crops"]
        return payload

    return app


HOME_PAGE = """<!DOCTYPE html>
<html lang="ru">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>Farm3D Online Market Hub</title>
<style>
:root { color-scheme: dark; --bg:#151a16; --card:#20261f; --line:#3a4437;
        --text:#eef1e7; --muted:#a8b19c; --accent:#d9a441; --good:#7fb35b; }
* { box-sizing: border-box; }
body { margin:0; background:var(--bg); color:var(--text);
       font-family:"Segoe UI",Arial,sans-serif; }
main { width:min(980px, calc(100% - 32px)); margin:32px auto 60px; }
h1 { font-size:26px; margin:0 0 4px; }
p.lead { color:var(--muted); margin:0 0 24px; }
.grid { display:grid; grid-template-columns:repeat(auto-fit,minmax(180px,1fr));
        gap:12px; margin-bottom:22px; }
.card { background:var(--card); border:1px solid var(--line); border-radius:12px;
        padding:16px; }
.card b { display:block; font-size:24px; margin-top:6px; color:var(--accent); }
.card span { color:var(--muted); font-size:13px; }
table { width:100%; border-collapse:collapse; background:var(--card);
        border:1px solid var(--line); border-radius:12px; overflow:hidden; }
th, td { text-align:left; padding:10px 12px; border-bottom:1px solid var(--line);
         font-size:14px; }
th { color:var(--muted); font-weight:600; }
tr:last-child td { border-bottom:0; }
#status { margin-top:16px; color:var(--muted); font-size:13px; white-space:pre-wrap; }
a { color:var(--accent); }
</style>
</head>
<body>
<main>
  <h1>Farm3D · Online Market Hub</h1>
  <p class="lead">Живая сводка продаж игры и внешних котировок.
     API: <a href="/docs">/docs</a> · <a href="/api/analytics/summary">JSON</a></p>
  <div class="grid">
    <div class="card"><span>Выручка</span><b id="revenue">—</b></div>
    <div class="card"><span>Продано</span><b id="liters">—</b></div>
    <div class="card"><span>Сделок</span><b id="count">—</b></div>
    <div class="card"><span>Средняя цена</span><b id="average">—</b></div>
  </div>
  <table>
    <thead><tr><th>Культура</th><th>Продажи</th><th>Литры</th><th>Выручка</th></tr></thead>
    <tbody id="crops"><tr><td colspan="4">Загрузка…</td></tr></tbody>
  </table>
  <div id="status"></div>
</main>
<script>
const fmt = n => new Intl.NumberFormat('ru-RU').format(Math.round(n || 0));
async function refresh() {
  try {
    const response = await fetch('/api/analytics/summary', {cache:'no-store'});
    if (!response.ok) throw new Error('HTTP ' + response.status);
    const data = await response.json();
    document.getElementById('revenue').textContent = fmt(data.total_revenue) + ' руб.';
    document.getElementById('liters').textContent = fmt(data.total_liters) + ' л';
    document.getElementById('count').textContent = fmt(data.sales_count);
    document.getElementById('average').textContent =
      (data.average_price_per_liter || 0).toFixed(2) + ' руб/л';
    const tbody = document.getElementById('crops');
    tbody.innerHTML = '';
    if (!data.by_crop || !data.by_crop.length) {
      tbody.innerHTML = '<tr><td colspan="4">Пока нет продаж. Запустите игру и продайте урожай.</td></tr>';
    } else {
      for (const row of data.by_crop) {
        const tr = document.createElement('tr');
        tr.innerHTML = '<td></td><td></td><td></td><td></td>';
        tr.children[0].textContent = row.crop;
        tr.children[1].textContent = row.sales;
        tr.children[2].textContent = fmt(row.liters) + ' л';
        tr.children[3].textContent = fmt(row.revenue) + ' руб.';
        tbody.appendChild(tr);
      }
    }
    const quotes = (data.market || []).length;
    document.getElementById('status').textContent =
      'Обновлено: ' + new Date().toLocaleTimeString('ru-RU') +
      ' · внешних котировок: ' + quotes;
  } catch (error) {
    document.getElementById('status').textContent =
      'Сервис недоступен: ' + error.message + '. Повтор через 5 секунд.';
  }
}
refresh();
setInterval(refresh, 5000);
</script>
</body>
</html>
"""


app = create_app()
