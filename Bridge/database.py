"""SQLite storage for Farm3D sales and external market quotes.

Every public function opens its own short-lived connection.  That is slower
than a shared pool but keeps FastAPI's thread pool free of cross-thread
``sqlite3`` misuse and makes the module easy to test with a temporary file.
"""

from __future__ import annotations

import os
import sqlite3
from contextlib import closing
from datetime import datetime, timezone
from pathlib import Path
from typing import Any

BRIDGE_DIR = Path(__file__).resolve().parent
DEFAULT_DB_PATH = BRIDGE_DIR / "data" / "farm3d.db"


def utc_now() -> str:
    return datetime.now(timezone.utc).isoformat(timespec="seconds")


def resolve_db_path(path: str | Path | None = None) -> Path:
    if path is not None:
        return Path(path)
    from_env = os.environ.get("FARM3D_BRIDGE_DB", "").strip()
    return Path(from_env) if from_env else DEFAULT_DB_PATH


def connect(db_path: str | Path) -> sqlite3.Connection:
    connection = sqlite3.connect(str(db_path), timeout=4.0)
    connection.row_factory = sqlite3.Row
    connection.execute("PRAGMA foreign_keys = ON")
    return connection


def init_db(db_path: str | Path) -> None:
    path = Path(db_path)
    path.parent.mkdir(parents=True, exist_ok=True)
    with closing(connect(path)) as connection:
        connection.execute("PRAGMA journal_mode = WAL")
        connection.executescript(
            """
            CREATE TABLE IF NOT EXISTS sales (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                created_at TEXT NOT NULL,
                game_day INTEGER NOT NULL,
                crop TEXT NOT NULL,
                liters REAL NOT NULL,
                value_rub INTEGER NOT NULL,
                farm TEXT NOT NULL DEFAULT 'Farm3D'
            );

            CREATE INDEX IF NOT EXISTS idx_sales_created
                ON sales (created_at);

            CREATE TABLE IF NOT EXISTS market_quotes (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                created_at TEXT NOT NULL,
                source TEXT NOT NULL,
                crop TEXT NOT NULL,
                price_per_1000l REAL NOT NULL,
                note TEXT NOT NULL DEFAULT ''
            );

            CREATE INDEX IF NOT EXISTS idx_quotes_crop
                ON market_quotes (crop, id);
            """
        )
        connection.commit()


def database_stats(db_path: str | Path) -> dict[str, Any]:
    """Run lightweight integrity checks used by ``/api/health``."""

    with closing(connect(db_path)) as connection:
        rows = connection.execute("SELECT COUNT(*) AS n FROM sales").fetchone()
        connection.execute("SELECT 1").fetchone()
        return {"sales": int(rows["n"]) if rows is not None else 0}


def insert_sale(
    db_path: str | Path,
    *,
    game_day: int,
    crop: str,
    liters: float,
    value_rub: int,
    farm: str,
) -> dict[str, Any]:
    created_at = utc_now()
    with closing(connect(db_path)) as connection:
        cursor = connection.execute(
            """
            INSERT INTO sales (created_at, game_day, crop, liters, value_rub, farm)
            VALUES (?, ?, ?, ?, ?, ?)
            """,
            (created_at, game_day, crop, liters, value_rub, farm),
        )
        connection.commit()
        sale_id = int(cursor.lastrowid or 0)
    return {
        "id": sale_id,
        "created_at": created_at,
        "game_day": game_day,
        "crop": crop,
        "liters": round(float(liters), 3),
        "value_rub": int(value_rub),
        "farm": farm,
    }


def list_sales(db_path: str | Path, limit: int = 50, offset: int = 0) -> list[dict[str, Any]]:
    with closing(connect(db_path)) as connection:
        rows = connection.execute(
            """
            SELECT id, created_at, game_day, crop, liters, value_rub, farm
            FROM sales
            ORDER BY id DESC
            LIMIT ? OFFSET ?
            """,
            (limit, offset),
        ).fetchall()
    return [dict(row) for row in rows]


def insert_quotes(
    db_path: str | Path,
    *,
    source: str,
    quotes: list[dict[str, Any]],
) -> int:
    if not quotes:
        return 0

    created_at = utc_now()
    with closing(connect(db_path)) as connection:
        connection.executemany(
            """
            INSERT INTO market_quotes
                (created_at, source, crop, price_per_1000l, note)
            VALUES (?, ?, ?, ?, ?)
            """,
            [
                (
                    created_at,
                    source,
                    quote["crop"],
                    float(quote["price_per_1000l"]),
                    str(quote.get("note", "")),
                )
                for quote in quotes
            ],
        )
        connection.commit()
    return len(quotes)


def latest_quotes(db_path: str | Path) -> list[dict[str, Any]]:
    with closing(connect(db_path)) as connection:
        rows = connection.execute(
            """
            SELECT q.crop, q.price_per_1000l, q.source, q.note, q.created_at
            FROM market_quotes AS q
            JOIN (
                SELECT crop, MAX(id) AS max_id
                FROM market_quotes
                GROUP BY crop
            ) AS latest ON latest.max_id = q.id
            ORDER BY q.crop
            """
        ).fetchall()
    return [dict(row) for row in rows]


def summary(db_path: str | Path) -> dict[str, Any]:
    with closing(connect(db_path)) as connection:
        totals = connection.execute(
            """
            SELECT COUNT(*) AS sales_count,
                   COALESCE(SUM(liters), 0) AS total_liters,
                   COALESCE(SUM(value_rub), 0) AS total_revenue
            FROM sales
            """
        ).fetchone()

        by_crop = connection.execute(
            """
            SELECT crop,
                   COUNT(*) AS sales,
                   COALESCE(SUM(liters), 0) AS liters,
                   COALESCE(SUM(value_rub), 0) AS revenue
            FROM sales
            GROUP BY crop
            ORDER BY revenue DESC
            """
        ).fetchall()

        by_day = connection.execute(
            """
            SELECT game_day,
                   COALESCE(SUM(liters), 0) AS liters,
                   COALESCE(SUM(value_rub), 0) AS revenue
            FROM sales
            GROUP BY game_day
            ORDER BY game_day
            """
        ).fetchall()

        recent = connection.execute(
            """
            SELECT id, created_at, game_day, crop, liters, value_rub, farm
            FROM sales
            ORDER BY id DESC
            LIMIT 10
            """
        ).fetchall()

    total_liters = float(totals["total_liters"] or 0.0)
    total_revenue = int(totals["total_revenue"] or 0)
    return {
        "sales_count": int(totals["sales_count"] or 0),
        "total_liters": round(total_liters, 1),
        "total_revenue": total_revenue,
        "average_price_per_liter": round(total_revenue / total_liters, 2)
        if total_liters > 0
        else 0.0,
        "by_crop": [
            {
                "crop": row["crop"],
                "sales": int(row["sales"]),
                "liters": round(float(row["liters"]), 1),
                "revenue": int(row["revenue"]),
            }
            for row in by_crop
        ],
        "by_day": [
            {
                "game_day": int(row["game_day"]),
                "liters": round(float(row["liters"]), 1),
                "revenue": int(row["revenue"]),
            }
            for row in by_day
        ],
        "recent": [dict(row) for row in recent],
    }
