"""Farm3D desktop market analyst.

Third project component: a Tkinter client that
* reads the FastAPI/SQLite statistics,
* parses an external HTML price table with BeautifulSoup,
* plots the farm economy with matplotlib,
* posts parsed quotes back to the hub so the game can use them.

Run ``python desktop.py --self-test`` for a windowless structural check.
"""

from __future__ import annotations

import argparse
import json
import sys
import tkinter as tk
from datetime import datetime
from pathlib import Path
from tkinter import filedialog, ttk
from typing import Any

import requests

from crops import load_crop_catalog
from market_parser import (
    SAMPLE_PATH,
    MarketParseError,
    ParseResult,
    parse_market_file,
    parse_market_html,
)

try:
    import matplotlib

    matplotlib.use("TkAgg")
    from matplotlib.backends.backend_tkagg import FigureCanvasTkAgg
    from matplotlib.figure import Figure

    MPL_AVAILABLE = True
    MPL_ERROR = ""
except Exception as exc:  # pragma: no cover - depends on the local Tk setup
    MPL_AVAILABLE = False
    MPL_ERROR = str(exc)

CONFIG_PATH = Path(__file__).resolve().with_name("config.json")
DEFAULT_API_URL = "http://127.0.0.1:8765"


class BridgeClientError(RuntimeError):
    """User-facing client error with a Russian explanation."""


def load_config() -> dict[str, Any]:
    try:
        with CONFIG_PATH.open("r", encoding="utf-8") as stream:
            payload = json.load(stream)
    except (OSError, ValueError):
        return {"api_url": DEFAULT_API_URL}
    return payload if isinstance(payload, dict) else {"api_url": DEFAULT_API_URL}


class BridgeClient:
    def __init__(self, base_url: str) -> None:
        url = (base_url or "").strip().rstrip("/")
        if not url.startswith(("http://", "https://")):
            raise BridgeClientError("Адрес API должен начинаться с http:// или https://")
        self.base_url = url

    def _request(
        self,
        method: str,
        path: str,
        payload: dict[str, Any] | None = None,
    ) -> dict[str, Any]:
        url = self.base_url + path
        try:
            response = requests.request(
                method,
                url,
                json=payload,
                timeout=4,
                headers={"Accept": "application/json"},
            )
        except requests.exceptions.ConnectionError as exc:
            raise BridgeClientError(
                "Сервер не запущен или недоступен. Запустите Bridge\\run_server.bat."
            ) from exc
        except requests.exceptions.Timeout as exc:
            raise BridgeClientError("Сервер не ответил за 4 секунды.") from exc
        except requests.RequestException as exc:
            raise BridgeClientError(f"Сетевая ошибка: {exc}") from exc

        try:
            data = response.json()
        except ValueError as exc:
            raise BridgeClientError(
                f"Сервер вернул не JSON (HTTP {response.status_code})."
            ) from exc

        if response.status_code >= 400:
            detail = data.get("detail") or data.get("error") or "неизвестная ошибка"
            raise BridgeClientError(f"HTTP {response.status_code}: {detail}")
        if not isinstance(data, dict):
            raise BridgeClientError("Неожиданный формат ответа сервера.")
        return data

    def health(self) -> dict[str, Any]:
        return self._request("GET", "/api/health")

    def summary(self) -> dict[str, Any]:
        return self._request("GET", "/api/analytics/summary")

    def post_quotes(self, result: ParseResult) -> dict[str, Any]:
        return self._request("POST", "/api/market/quotes", result.as_payload())


class FarmAnalystApp:
    def __init__(self, headless: bool = False) -> None:
        self.headless = headless
        self.config = load_config()
        self.catalog = load_crop_catalog()
        self._figure: Figure | None = None
        self._canvas: FigureCanvasTkAgg | None = None
        self._last_summary: dict[str, Any] = {}

        self.root = tk.Tk()
        self.root.withdraw()
        self.root.title("Farm3D · Аналитик рынка")
        self.root.geometry("1180x760")
        self.root.minsize(980, 620)

        self.api_var = tk.StringVar(value=str(self.config.get("api_url", DEFAULT_API_URL)))
        self.html_var = tk.StringVar(value=str(SAMPLE_PATH))
        self.status_var = tk.StringVar(value="Готово. Обновите сводку или импортируйте котировки.")
        self.total_revenue_var = tk.StringVar(value="—")
        self.total_liters_var = tk.StringVar(value="—")
        self.total_sales_var = tk.StringVar(value="—")

        self._build_ui()
        if not headless:
            self.root.deiconify()

    # ------------------------------------------------------------------ UI
    def _build_ui(self) -> None:
        outer = ttk.Frame(self.root, padding=12)
        outer.pack(fill="both", expand=True)

        api_row = ttk.Frame(outer)
        api_row.pack(fill="x", pady=(0, 6))
        ttk.Label(api_row, text="API").pack(side="left")
        ttk.Entry(api_row, textvariable=self.api_var, width=42).pack(
            side="left", padx=6
        )
        ttk.Button(api_row, text="Обновить", command=self.refresh).pack(side="left")
        ttk.Button(api_row, text="Проверить связь", command=self.check_health).pack(
            side="left", padx=6
        )
        self.status_label = ttk.Label(
            api_row, textvariable=self.status_var, foreground="#385a2b"
        )
        self.status_label.pack(side="left", padx=10, fill="x", expand=True)

        html_row = ttk.Frame(outer)
        html_row.pack(fill="x", pady=(0, 10))
        ttk.Label(html_row, text="HTML").pack(side="left")
        ttk.Entry(html_row, textvariable=self.html_var).pack(
            side="left", padx=6, fill="x", expand=True
        )
        ttk.Button(html_row, text="Файл…", command=self.choose_html).pack(side="left")
        ttk.Button(html_row, text="Спарсить и отправить", command=self.parse_and_send).pack(
            side="left", padx=6
        )

        totals = ttk.Frame(outer)
        totals.pack(fill="x", pady=(0, 8))
        for title, variable in (
            ("Выручка", self.total_revenue_var),
            ("Продано", self.total_liters_var),
            ("Сделок", self.total_sales_var),
        ):
            card = ttk.LabelFrame(totals, text=title, padding=(14, 6))
            card.pack(side="left", padx=(0, 8))
            ttk.Label(card, textvariable=variable, font=("Segoe UI", 15, "bold")).pack(
                anchor="w"
            )

        panes = ttk.PanedWindow(outer, orient="horizontal")
        panes.pack(fill="both", expand=True)

        left = ttk.Frame(panes, padding=(0, 0, 8, 0))
        right = ttk.LabelFrame(panes, text="Динамика", padding=6)
        panes.add(left, weight=1)
        panes.add(right, weight=1)

        self.notebook = ttk.Notebook(left)
        self.notebook.pack(fill="both", expand=True)

        summary_tab = ttk.Frame(self.notebook)
        quotes_tab = ttk.Frame(self.notebook)
        log_tab = ttk.Frame(self.notebook)
        self.notebook.add(summary_tab, text="Сводка")
        self.notebook.add(quotes_tab, text="Котировки")
        self.notebook.add(log_tab, text="Журнал")

        self.summary_tree = ttk.Treeview(
            summary_tab,
            columns=("crop", "sales", "liters", "revenue"),
            show="headings",
            height=14,
        )
        for column, title, width in (
            ("crop", "Культура", 150),
            ("sales", "Сделок", 70),
            ("liters", "Литры", 100),
            ("revenue", "Выручка, руб.", 130),
        ):
            self.summary_tree.heading(column, text=title)
            self.summary_tree.column(column, width=width, anchor="w")
        self.summary_tree.pack(fill="both", expand=True, side="left")
        summary_scroll = ttk.Scrollbar(
            summary_tab, orient="vertical", command=self.summary_tree.yview
        )
        summary_scroll.pack(side="right", fill="y")
        self.summary_tree.configure(yscrollcommand=summary_scroll.set)

        self.quotes_tree = ttk.Treeview(
            quotes_tab,
            columns=("crop", "price", "source"),
            show="headings",
            height=14,
        )
        for column, title, width in (
            ("crop", "Культура", 150),
            ("price", "Цена / 1000 л", 120),
            ("source", "Источник", 170),
        ):
            self.quotes_tree.heading(column, text=title)
            self.quotes_tree.column(column, width=width, anchor="w")
        self.quotes_tree.pack(fill="both", expand=True, side="left")
        quotes_scroll = ttk.Scrollbar(
            quotes_tab, orient="vertical", command=self.quotes_tree.yview
        )
        quotes_scroll.pack(side="right", fill="y")
        self.quotes_tree.configure(yscrollcommand=quotes_scroll.set)

        self.log_text = tk.Text(log_tab, height=14, wrap="word", state="disabled")
        self.log_text.pack(fill="both", expand=True)

        if MPL_AVAILABLE:
            self._figure = Figure(figsize=(5.4, 5.0), dpi=100, facecolor="#f4f1e8")
            self._canvas = FigureCanvasTkAgg(self._figure, master=right)
            self._canvas.get_tk_widget().pack(fill="both", expand=True)
            self._draw_empty("Нажмите «Обновить», чтобы построить график.")
        else:
            ttk.Label(
                right,
                text="Графики недоступны.\n" + MPL_ERROR,
                wraplength=420,
                justify="left",
            ).pack(fill="both", expand=True, padx=16, pady=16)

    # -------------------------------------------------------------- actions
    def _client(self) -> BridgeClient:
        return BridgeClient(self.api_var.get())

    def check_health(self) -> None:
        try:
            data = self._client().health()
            self._set_status(
                f"Сервер онлайн · БД: {data.get('database')} · продаж: {data.get('sales')}",
                error=False,
            )
            self._log("Проверка связи успешна.")
        except Exception as exc:
            self._fail(exc)

    def refresh(self) -> None:
        try:
            summary = self._client().summary()
            self._last_summary = summary
            self._render_summary(summary)
            self._render_quotes(summary.get("market", []))
            self._draw_chart(summary)
            stamp = datetime.now().strftime("%H:%M:%S")
            self._set_status(
                f"Обновлено в {stamp} · сделок: {summary.get('sales_count', 0)}",
                error=False,
            )
            self._log("Сводка обновлена.")
        except Exception as exc:
            self._fail(exc)

    def choose_html(self) -> None:
        path = filedialog.askopenfilename(
            title="Выберите HTML-страницу с котировками",
            filetypes=(("HTML", "*.html *.htm"), ("Все файлы", "*.*")),
        )
        if path:
            self.html_var.set(path)

    def parse_and_send(self) -> None:
        source = self.html_var.get().strip()
        if not source:
            self._fail(BridgeClientError("Укажите путь к HTML-файлу или URL."))
            return

        try:
            if source.startswith(("http://", "https://")):
                try:
                    response = requests.get(source, timeout=6)
                    response.raise_for_status()
                except requests.RequestException as exc:
                    raise BridgeClientError(f"Не удалось скачать страницу: {exc}") from exc
                parsed = parse_market_html(response.text, source=source[:80])
            else:
                parsed = parse_market_file(source)
            self._render_parsed_preview(parsed)

            result = self._client().post_quotes(parsed)
            skipped = result.get("skipped") or []
            note = f" Отправлено: {result.get('accepted', 0)}."
            if skipped:
                note += " Пропущено: " + ", ".join(map(str, skipped)) + "."
            self._set_status("Котировки импортированы." + note, error=False)
            self._log("Импорт: " + note.strip())
            self.refresh()
        except (MarketParseError, BridgeClientError) as exc:
            self._fail(exc)
        except Exception as exc:
            self._fail(BridgeClientError(f"Неожиданная ошибка импорта: {exc}"))

    # -------------------------------------------------------------- render
    def _render_summary(self, summary: dict[str, Any]) -> None:
        self.summary_tree.delete(*self.summary_tree.get_children())
        total_liters = float(summary.get("total_liters", 0) or 0)
        total_revenue = int(summary.get("total_revenue", 0) or 0)
        count = int(summary.get("sales_count", 0) or 0)
        self.total_revenue_var.set(f"{total_revenue:,}".replace(",", " ") + " руб.")
        self.total_liters_var.set(f"{total_liters:,.0f}".replace(",", " ") + " л")
        self.total_sales_var.set(str(count))

        for row in summary.get("by_crop", []) or []:
            crop = str(row.get("crop", ""))
            name = self._crop_name(crop)
            liters = float(row.get("liters", 0) or 0)
            revenue = int(row.get("revenue", 0) or 0)
            self.summary_tree.insert(
                "",
                "end",
                values=(
                    name,
                    row.get("sales", 0),
                    f"{liters:,.0f}".replace(",", " "),
                    f"{revenue:,}".replace(",", " "),
                ),
            )

    def _render_quotes(self, quotes: list[dict[str, Any]]) -> None:
        self.quotes_tree.delete(*self.quotes_tree.get_children())
        for quote in quotes or []:
            crop = str(quote.get("crop", ""))
            price = float(quote.get("quote_price_per_1000l", 0) or 0)
            self.quotes_tree.insert(
                "",
                "end",
                values=(
                    self._crop_name(crop),
                    f"{price:,.0f}".replace(",", " "),
                    str(quote.get("source", "")),
                ),
            )

    def _render_parsed_preview(self, parsed: ParseResult) -> None:
        self.quotes_tree.delete(*self.quotes_tree.get_children())
        for quote in parsed.quotes:
            self.quotes_tree.insert(
                "",
                "end",
                values=(
                    self._crop_name(quote["crop"]),
                    f"{quote['price_per_1000l']:,.0f}".replace(",", " "),
                    parsed.source,
                ),
            )

    def _draw_chart(self, summary: dict[str, Any]) -> None:
        if not MPL_AVAILABLE or self._figure is None or self._canvas is None:
            return

        crops = summary.get("by_crop", []) or []
        days = summary.get("by_day", []) or []
        if not crops and not days:
            self._draw_empty("Нет продаж: запустите игру и продайте урожай.")
            return

        self._figure.clear()
        bar_axis = self._figure.add_subplot(211)
        line_axis = self._figure.add_subplot(212)

        if crops:
            names = [self._crop_name(str(row.get("crop", ""))) for row in crops]
            revenue = [int(row.get("revenue", 0) or 0) for row in crops]
            bars = bar_axis.bar(names, revenue, color="#c98b2e")
            bar_axis.set_title("Выручка по культурам, руб.", fontsize=10)
            bar_axis.tick_params(axis="x", labelrotation=20, labelsize=8)
            bar_axis.tick_params(axis="y", labelsize=8)
            bar_axis.spines["top"].set_visible(False)
            bar_axis.spines["right"].set_visible(False)
            for bar, value in zip(bars, revenue):
                bar_axis.text(
                    bar.get_x() + bar.get_width() / 2,
                    value,
                    f"{value:,}".replace(",", " "),
                    ha="center",
                    va="bottom",
                    fontsize=8,
                )
        else:
            bar_axis.text(0.5, 0.5, "Нет данных по культурам", ha="center", va="center")
            bar_axis.set_axis_off()

        if days:
            x = [int(row.get("game_day", 0) or 0) for row in days]
            revenue = [int(row.get("revenue", 0) or 0) for row in days]
            line_axis.plot(x, revenue, color="#4c7a34", marker="o", linewidth=2)
            line_axis.fill_between(x, revenue, color="#4c7a34", alpha=0.15)
            line_axis.set_title("Выручка по игровым дням", fontsize=10)
            line_axis.set_xlabel("Игровой день", fontsize=8)
            line_axis.tick_params(labelsize=8)
            line_axis.spines["top"].set_visible(False)
            line_axis.spines["right"].set_visible(False)
        else:
            line_axis.text(0.5, 0.5, "Нет данных по дням", ha="center", va="center")
            line_axis.set_axis_off()

        self._figure.tight_layout()
        self._canvas.draw_idle()

    def _draw_empty(self, message: str) -> None:
        if not MPL_AVAILABLE or self._figure is None or self._canvas is None:
            return
        self._figure.clear()
        axis = self._figure.add_subplot(111)
        axis.text(0.5, 0.5, message, ha="center", va="center", wrap=True, fontsize=10)
        axis.set_axis_off()
        self._canvas.draw_idle()

    # --------------------------------------------------------------- helpers
    def _crop_name(self, crop: str) -> str:
        info = self.catalog.get(crop)
        return str(info["name"]) if info else crop

    def _set_status(self, message: str, error: bool) -> None:
        self.status_var.set(message)
        try:
            self.status_label.configure(foreground="#8a2d20" if error else "#385a2b")
        except (AttributeError, tk.TclError):
            pass

    def _log(self, message: str) -> None:
        stamp = datetime.now().strftime("%H:%M:%S")
        try:
            self.log_text.configure(state="normal")
            self.log_text.insert("end", f"[{stamp}] {message}\n")
            self.log_text.see("end")
            self.log_text.configure(state="disabled")
        except tk.TclError:
            pass

    def _fail(self, exc: Exception) -> None:
        text = str(exc) or exc.__class__.__name__
        self._set_status("Ошибка: " + text, error=True)
        self._log("Ошибка: " + text)

    def destroy(self) -> None:
        try:
            self.root.destroy()
        except tk.TclError:
            pass

    def run(self) -> None:
        self.root.mainloop()


def run_self_test() -> int:
    app = FarmAnalystApp(headless=True)
    try:
        demo_summary = {
            "sales_count": 3,
            "total_liters": 3250.0,
            "total_revenue": 3810,
            "average_price_per_liter": 1.17,
            "by_crop": [
                {"crop": "wheat", "sales": 2, "liters": 2000.0, "revenue": 2210},
                {"crop": "barley", "sales": 1, "liters": 1250.0, "revenue": 1600},
            ],
            "by_day": [
                {"game_day": 3, "liters": 1000.0, "revenue": 1100},
                {"game_day": 4, "liters": 2250.0, "revenue": 2710},
            ],
            "market": [
                {
                    "crop": "wheat",
                    "quote_price_per_1000l": 1085,
                    "source": "selftest",
                }
            ],
        }
        app._render_summary(demo_summary)
        app._render_quotes(demo_summary["market"])
        app._draw_chart(demo_summary)
        parsed = parse_market_file(SAMPLE_PATH)
        app._render_parsed_preview(parsed)
        app.root.update_idletasks()
        print(
            "FARM3D_DESKTOP_SELFTEST_OK quotes="
            f"{len(parsed.quotes)} crops={len(demo_summary['by_crop'])} "
            f"matplotlib={MPL_AVAILABLE}"
        )
        return 0
    finally:
        app.destroy()


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="Farm3D desktop market analyst")
    parser.add_argument(
        "--self-test",
        action="store_true",
        help="build the UI, render demo data and exit without showing a window",
    )
    arguments = parser.parse_args(argv)
    if arguments.self_test:
        return run_self_test()

    try:
        app = FarmAnalystApp()
    except Exception as exc:
        print("Не удалось запустить окно аналитика: " + str(exc), file=sys.stderr)
        return 1
    app.run()
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
