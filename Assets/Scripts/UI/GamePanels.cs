using System;
using System.Collections.Generic;
using System.Text;
using Farm3D.Core;
using Farm3D.Economy;
using Farm3D.Fields;
using Farm3D.Vehicles;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Farm3D.UI
{
    public enum GamePanel
    {
        None = 0,
        Shop = 1,
        Market = 2,
        Calendar = 3,
        Help = 4,
        Map = 5,
        Saves = 6,
        Rating = 7
    }

    /// <summary>
    /// Stage 5 full-screen panels: machinery shop, grain market, calendar,
    /// help, farm map and three save slots. Built entirely from code with the
    /// shared dark graphite theme.
    /// </summary>
    public sealed class GamePanels : MonoBehaviour
    {
        private static readonly Color OverlayColor = UITheme.Overlay;
        private static readonly Color WindowColor = UITheme.Paper;
        private static readonly Color RowColor = UITheme.PaperAlt;
        private static readonly Color RowAltColor = UITheme.PaperDeep;
        private static readonly Color AccentColor = UITheme.Orange;
        private static readonly Color TextColor = UITheme.Ink;
        private static readonly Color MutedColor = UITheme.InkSoft;
        private static readonly Color GoodColor = UITheme.Good;
        private static readonly Color BadColor = UITheme.Bad;

        private const float WindowWidth = 1400f;
        private const float WindowHeight = 820f;
        private const float ContentWidth = 1352f;
        private const float ContentHeight = 650f;
        private const int TestMoneyGrant = 100000;

        private sealed class ShopRow
        {
            public MachineDefinition Definition;
            public TextMeshProUGUI Owned;
            public Button Buy;
            public TextMeshProUGUI BuyLabel;
        }

        private sealed class MarketRow
        {
            public CropDefinition Crop;
            public TextMeshProUGUI BasePrice;
            public TextMeshProUGUI Price;
            public TextMeshProUGUI Trend;
            public TextMeshProUGUI History;
            public TextMeshProUGUI Forecast;
        }

        private sealed class SaveRow
        {
            public int Slot;
            public TextMeshProUGUI Summary;
            public TextMeshProUGUI Date;
            public Button Save;
            public Button Load;
            public Button Delete;
        }

        private GameObject _overlay;
        private RectTransform _window;
        private RectTransform _content;
        private TextMeshProUGUI _title;
        private TextMeshProUGUI _footer;
        private readonly Dictionary<GamePanel, RectTransform> _pages =
            new Dictionary<GamePanel, RectTransform>();
        private readonly Dictionary<GamePanel, Button> _tabs =
            new Dictionary<GamePanel, Button>();
        private GamePanel _current;
        private float _refreshTimer;
        private float _savedTimeScale = 1f;
        private bool _paused;

        private RectTransform _shopPage;
        private TextMeshProUGUI _shopFleet;
        private readonly List<ShopRow> _shopRows = new List<ShopRow>();
        private RectTransform _marketPage;
        private TextMeshProUGUI _marketSummary;
        private readonly List<MarketRow> _marketRows = new List<MarketRow>();
        private RectTransform _calendarPage;
        private TextMeshProUGUI _calendarHeader;
        private readonly List<TextMeshProUGUI> _monthCells = new List<TextMeshProUGUI>();
        private readonly List<Image> _monthPanels = new List<Image>();
        private TextMeshProUGUI _calendarCrops;
        private TextMeshProUGUI _calendarStatus;
        private TextMeshProUGUI _environmentStatus;
        private Button _grantMoneyButton;
        private string _calendarNote = "Время идёт плавно: 1 игровой час = 2 реальные минуты.";
        private RectTransform _helpPage;
        private TextMeshProUGUI _helpText;
        private RectTransform _mapPage;
        private RectTransform _mapArea;
        private TextMeshProUGUI _mapLegend;
        private readonly List<GameObject> _mapMarkers = new List<GameObject>();
        private RectTransform _savesPage;
        private TextMeshProUGUI _savesPath;
        private readonly List<SaveRow> _saveRows = new List<SaveRow>();
        private RectTransform _ratingPage;
        private TextMeshProUGUI _ratingStatus;
        private TextMeshProUGUI _ratingFooter;
        private readonly List<TextMeshProUGUI> _ratingRows = new List<TextMeshProUGUI>();

        public bool IsOpen => _overlay != null && _overlay.activeSelf;
        public GamePanel Current => _current;
        public string EnvironmentStatusText =>
            _environmentStatus != null ? _environmentStatus.text : string.Empty;
        public bool EnvironmentControlsReady =>
            _environmentStatus != null && _monthCells.Count == 12 && _grantMoneyButton != null;

        public static GamePanels Create(Transform parent)
        {
            var go = new GameObject(
                "Game Panels",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(GraphicRaycaster),
                typeof(GamePanels));
            go.transform.SetParent(parent, false);

            var canvas = go.GetComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 100;

            var panels = go.GetComponent<GamePanels>();
            panels.Build();
            return panels;
        }

        private void Build()
        {
            var root = GetComponent<RectTransform>();
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;

            BuildOverlay();
            BuildShopPage();
            BuildMarketPage();
            BuildCalendarPage();
            BuildHelpPage();
            BuildMapPage();
            BuildSavesPage();
            BuildRatingPage();
            UpdateTabs();

            _overlay.SetActive(false);
        }

        private void BuildOverlay()
        {
            RectTransform overlayRect = CreatePanel(
                transform,
                "Overlay",
                Vector2.zero,
                Vector2.one,
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                Vector2.zero,
                OverlayColor);
            _overlay = overlayRect.gameObject;
            overlayRect.offsetMin = Vector2.zero;
            overlayRect.offsetMax = Vector2.zero;
            var overlayImage = overlayRect.GetComponent<Image>();
            if (overlayImage != null)
            {
                // A full-screen dimmer must stay rectangular.
                overlayImage.sprite = null;
                overlayImage.type = Image.Type.Simple;
            }

            _window = CreatePanel(
                overlayRect,
                "Window",
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(WindowWidth, WindowHeight),
                WindowColor);

            CreatePanel(
                _window,
                "Accent",
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 1f),
                Vector2.zero,
                new Vector2(0f, 4f),
                AccentColor);

            _title = CreateText(
                _window,
                "Title",
                "FARM3D · ЭКОНОМИКА И УПРАВЛЕНИЕ",
                24f,
                AccentColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(24f, -14f),
                new Vector2(1000f, 30f));

            CreateButton(
                _window,
                "Close",
                "Esc",
                new Vector2(1296f, -12f),
                new Vector2(80f, 34f),
                Close);

            var tabs = new[]
            {
                GamePanel.Shop,
                GamePanel.Market,
                GamePanel.Calendar,
                GamePanel.Map,
                GamePanel.Saves,
                GamePanel.Help,
                GamePanel.Rating
            };

            for (int i = 0; i < tabs.Length; i++)
            {
                GamePanel panel = tabs[i];
                Button button = CreateButton(
                    _window,
                    "Tab " + panel,
                    TabLabel(panel),
                    new Vector2(24f + i * 192f, -56f),
                    new Vector2(170f, 38f),
                    () => Show(panel));
                _tabs[panel] = button;
            }

            _content = CreatePanel(
                _window,
                "Content",
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(24f, -108f),
                new Vector2(ContentWidth, ContentHeight),
                new Color(0f, 0f, 0f, 0f));

            _footer = CreateText(
                _window,
                "Footer",
                "B — магазин   J — рынок   K — время/погода   M — карта   L — рейтинг   F1 — помощь   F3 — сохранения   F5/F9 — быстрое сохранение/загрузка",
                13f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(24f, -786f),
                new Vector2(1320f, 22f));
        }

        private static string TabLabel(GamePanel panel)
        {
            switch (panel)
            {
                case GamePanel.Shop:
                    return "Магазин";
                case GamePanel.Market:
                    return "Рынок";
                case GamePanel.Calendar:
                    return "Время";
                case GamePanel.Map:
                    return "Карта";
                case GamePanel.Saves:
                    return "Сохранения";
                case GamePanel.Help:
                    return "Помощь";
                case GamePanel.Rating:
                    return "Рейтинг";
                default:
                    return "—";
            }
        }

        private static string PanelTitle(GamePanel panel)
        {
            switch (panel)
            {
                case GamePanel.Shop:
                    return "МАГАЗИН ТЕХНИКИ";
                case GamePanel.Market:
                    return "РЫНОК ЗЕРНА";
                case GamePanel.Calendar:
                    return "ВРЕМЯ, ПОГОДА И СЕЗОН";
                case GamePanel.Map:
                    return "КАРТА ФЕРМЫ";
                case GamePanel.Saves:
                    return "СОХРАНЕНИЯ";
                case GamePanel.Help:
                    return "ПОМОЩЬ";
                case GamePanel.Rating:
                    return "РЕЙТИНГ ФЕРМ";
                default:
                    return "FARM3D";
            }
        }

        private RectTransform CreatePage(string name, GamePanel panel)
        {
            RectTransform page = CreatePanel(
                _content,
                name,
                Vector2.zero,
                Vector2.one,
                new Vector2(0f, 1f),
                Vector2.zero,
                Vector2.zero,
                new Color(0f, 0f, 0f, 0f));
            page.offsetMin = Vector2.zero;
            page.offsetMax = Vector2.zero;
            _pages[panel] = page;
            return page;
        }

        private void BuildShopPage()
        {
            _shopPage = CreatePage("Shop Page", GamePanel.Shop);

            CreateText(
                _shopPage,
                "Note",
                "Стартовый набор уже в хозяйстве. Покупка добавляет ещё одну рабочую единицу техники.",
                15f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(0f, 0f),
                new Vector2(1320f, 24f));

            CreateText(
                _shopPage,
                "Header Name",
                "ТЕХНИКА",
                14f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(16f, -34f),
                new Vector2(500f, 20f));
            CreateText(
                _shopPage,
                "Header Price",
                "ЦЕНА",
                14f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(560f, -34f),
                new Vector2(160f, 20f));
            CreateText(
                _shopPage,
                "Header Owned",
                "В ХОЗЯЙСТВЕ",
                14f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(730f, -34f),
                new Vector2(180f, 20f));

            MachineCatalog catalog = MachineCatalog.Load();
            if (catalog != null && catalog.Machines != null)
            {
                for (int i = 0; i < catalog.Machines.Length; i++)
                {
                    MachineDefinition definition = catalog.Machines[i];
                    if (definition == null)
                    {
                        continue;
                    }

                    RectTransform row = CreatePanel(
                        _shopPage,
                        "Shop Row " + definition.Id,
                        new Vector2(0f, 1f),
                        new Vector2(0f, 1f),
                        new Vector2(0f, 1f),
                        new Vector2(0f, -62f - i * 82f),
                        new Vector2(1320f, 72f),
                        i % 2 == 0 ? RowColor : RowAltColor);

                    CreateText(
                        row,
                        "Name",
                        definition.DisplayName,
                        19f,
                        TextColor,
                        TextAlignmentOptions.TopLeft,
                        new Vector2(16f, -8f),
                        new Vector2(520f, 24f));
                    CreateText(
                        row,
                        "Description",
                        definition.Description,
                        14f,
                        MutedColor,
                        TextAlignmentOptions.TopLeft,
                        new Vector2(16f, -34f),
                        new Vector2(520f, 32f),
                        true);

                    CreateText(
                        row,
                        "Price",
                        Format.Money(definition.Price),
                        18f,
                        AccentColor,
                        TextAlignmentOptions.TopLeft,
                        new Vector2(560f, -22f),
                        new Vector2(160f, 26f));

                    TextMeshProUGUI owned = CreateText(
                        row,
                        "Owned",
                        "× 0",
                        18f,
                        TextColor,
                        TextAlignmentOptions.TopLeft,
                        new Vector2(730f, -22f),
                        new Vector2(180f, 26f));

                    MachineDefinition captured = definition;
                    Button buy = CreateButton(
                        row,
                        "Buy",
                        "Купить",
                        new Vector2(1080f, -14f),
                        new Vector2(220f, 44f),
                        () => BuyMachine(captured));

                    _shopRows.Add(new ShopRow
                    {
                        Definition = definition,
                        Owned = owned,
                        Buy = buy,
                        BuyLabel = buy.GetComponentInChildren<TextMeshProUGUI>()
                    });
                }
            }

            _shopFleet = CreateText(
                _shopPage,
                "Fleet",
                string.Empty,
                15f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(0f, -580f),
                new Vector2(1320f, 24f));
        }

        private void BuyMachine(MachineDefinition definition)
        {
            GameContext context = Game.Context;
            if (context == null || context.Shop == null || definition == null)
            {
                return;
            }

            context.Shop.Buy(definition.Id);
            RefreshShop();
        }

        private void RefreshShop()
        {
            GameContext context = Game.Context;
            if (context == null || context.Shop == null)
            {
                return;
            }

            for (int i = 0; i < _shopRows.Count; i++)
            {
                ShopRow row = _shopRows[i];
                if (row.Definition == null)
                {
                    continue;
                }

                row.Owned.text = "× " + context.Shop.OwnedCount(row.Definition.Id);
                bool affordable = context.Shop.CanAfford(row.Definition);
                row.Buy.interactable = affordable;
                if (row.BuyLabel != null)
                {
                    row.BuyLabel.text = affordable ? "Купить" : "Нет денег";
                }
            }

            if (_shopFleet != null && context.Vehicles != null)
            {
                _shopFleet.text = "Тракторы: "
                                  + context.Vehicles.Tractors.Count
                                  + "   Комбайны: "
                                  + context.Vehicles.Combines.Count
                                  + "   Прицепы: "
                                  + context.Vehicles.Trailers.Count
                                  + "   Орудия: "
                                  + context.Vehicles.Implements.Count;
            }
        }

        private void BuildMarketPage()
        {
            _marketPage = CreatePage("Market Page", GamePanel.Market);

            CreateText(
                _marketPage,
                "Note",
                "Цены за 1 000 л. Дрейф происходит раз в игровой день; прогноз — простая линейная оценка.",
                15f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(0f, 0f),
                new Vector2(1320f, 24f));

            CreateText(
                _marketPage,
                "Header Name",
                "КУЛЬТУРА",
                14f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(16f, -34f),
                new Vector2(220f, 20f));
            CreateText(
                _marketPage,
                "Header Base",
                "БАЗА",
                14f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(250f, -34f),
                new Vector2(150f, 20f));
            CreateText(
                _marketPage,
                "Header Price",
                "СЕЙЧАС",
                14f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(410f, -34f),
                new Vector2(180f, 20f));
            CreateText(
                _marketPage,
                "Header Trend",
                "ТРЕНД",
                14f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(600f, -34f),
                new Vector2(100f, 20f));
            CreateText(
                _marketPage,
                "Header History",
                "ИСТОРИЯ",
                14f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(720f, -34f),
                new Vector2(380f, 20f));
            CreateText(
                _marketPage,
                "Header Forecast",
                "ПРОГНОЗ",
                14f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(1120f, -34f),
                new Vector2(180f, 20f));

            CropDatabase crops = CropDatabase.Load();
            if (crops != null && crops.Crops != null)
            {
                for (int i = 0; i < crops.Crops.Length; i++)
                {
                    CropDefinition crop = crops.Crops[i];
                    if (crop == null)
                    {
                        continue;
                    }

                    RectTransform row = CreatePanel(
                        _marketPage,
                        "Market Row " + crop.Id,
                        new Vector2(0f, 1f),
                        new Vector2(0f, 1f),
                        new Vector2(0f, 1f),
                        new Vector2(0f, -62f - i * 92f),
                        new Vector2(1320f, 82f),
                        i % 2 == 0 ? RowColor : RowAltColor);

                    CreateText(
                        row,
                        "Name",
                        crop.DisplayName,
                        19f,
                        TextColor,
                        TextAlignmentOptions.TopLeft,
                        new Vector2(16f, -10f),
                        new Vector2(220f, 26f));
                    CreateText(
                        row,
                        "Yield",
                        Format.Number(Mathf.RoundToInt(crop.YieldLPerHa)) + " л/га",
                        13f,
                        MutedColor,
                        TextAlignmentOptions.TopLeft,
                        new Vector2(16f, -42f),
                        new Vector2(220f, 20f));

                    TextMeshProUGUI basePrice = CreateText(
                        row,
                        "Base",
                        Format.Number(Mathf.RoundToInt(crop.PricePer1000L)),
                        18f,
                        MutedColor,
                        TextAlignmentOptions.TopLeft,
                        new Vector2(250f, -20f),
                        new Vector2(150f, 26f));
                    TextMeshProUGUI price = CreateText(
                        row,
                        "Price",
                        "—",
                        20f,
                        AccentColor,
                        TextAlignmentOptions.TopLeft,
                        new Vector2(410f, -20f),
                        new Vector2(180f, 26f));
                    TextMeshProUGUI trend = CreateText(
                        row,
                        "Trend",
                        "→",
                        22f,
                        MutedColor,
                        TextAlignmentOptions.TopLeft,
                        new Vector2(600f, -18f),
                        new Vector2(100f, 28f));
                    TextMeshProUGUI history = CreateText(
                        row,
                        "History",
                        "—",
                        15f,
                        MutedColor,
                        TextAlignmentOptions.TopLeft,
                        new Vector2(720f, -22f),
                        new Vector2(380f, 26f));
                    TextMeshProUGUI forecast = CreateText(
                        row,
                        "Forecast",
                        "—",
                        16f,
                        TextColor,
                        TextAlignmentOptions.TopLeft,
                        new Vector2(1120f, -20f),
                        new Vector2(180f, 26f));

                    _marketRows.Add(new MarketRow
                    {
                        Crop = crop,
                        BasePrice = basePrice,
                        Price = price,
                        Trend = trend,
                        History = history,
                        Forecast = forecast
                    });
                }
            }

            _marketSummary = CreateText(
                _marketPage,
                "Summary",
                string.Empty,
                15f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(0f, -570f),
                new Vector2(1320f, 24f));
        }

        private void RefreshMarket()
        {
            GameContext context = Game.Context;
            if (context == null || context.Market == null)
            {
                return;
            }

            MarketSystem market = context.Market;
            for (int i = 0; i < _marketRows.Count; i++)
            {
                MarketRow row = _marketRows[i];
                if (row.Crop == null)
                {
                    continue;
                }

                float price = market.GetPricePer1000L(row.Crop.Id);
                float multiplier = market.GetMultiplier(row.Crop.Id);
                float trend = market.GetTrend(row.Crop.Id);
                float forecast = market.GetForecastMultiplier(row.Crop.Id);

                row.BasePrice.text = Format.Number(Mathf.RoundToInt(row.Crop.PricePer1000L));
                row.Price.text = Format.Number(Mathf.RoundToInt(price))
                                 + "  (" + Mathf.RoundToInt(multiplier * 100f) + "%)";
                row.Trend.text = trend > 0.005f ? "↑" : trend < -0.005f ? "↓" : "→";
                row.Trend.color = trend > 0.005f
                    ? GoodColor
                    : trend < -0.005f
                        ? BadColor
                        : MutedColor;

                IReadOnlyList<float> history = market.GetHistory(row.Crop.Id);
                var builder = new StringBuilder();
                int start = Mathf.Max(0, history.Count - 5);
                for (int h = start; h < history.Count; h++)
                {
                    if (builder.Length > 0)
                    {
                        builder.Append(" → ");
                    }

                    builder.Append(Mathf.RoundToInt(history[h] * 100f));
                    builder.Append('%');
                }

                row.History.text = builder.Length > 0 ? builder.ToString() : "—";
                row.Forecast.text = Mathf.RoundToInt(forecast * 100f) + "%";
                row.Forecast.color = forecast >= multiplier ? GoodColor : BadColor;
            }

            if (_marketSummary != null && context.SellPoint != null)
            {
                string online = context.Online != null
                    ? " · Онлайн: " + context.Online.StatusText
                    : string.Empty;
                _marketSummary.text = "Точка продажи: ×"
                                      + Format.Decimal(context.SellPoint.PriceMultiplier, 2)
                                      + " · груз игрока: "
                                      + Format.Liters(context.Cargo != null ? context.Cargo.TotalLiters : 0f)
                                      + online;
            }
        }

        private void BuildCalendarPage()
        {
            _calendarPage = CreatePage("Calendar Page", GamePanel.Calendar);

            _calendarHeader = CreateText(
                _calendarPage,
                "Header",
                string.Empty,
                21f,
                AccentColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(0f, 0f),
                new Vector2(1320f, 30f));

            for (int i = 0; i < 12; i++)
            {
                int month = i + 1;
                RectTransform cell = CreatePanel(
                    _calendarPage,
                    "Month " + month,
                    new Vector2(0f, 1f),
                    new Vector2(0f, 1f),
                    new Vector2(0f, 1f),
                    new Vector2((i % 4) * 330f, -34f - (i / 4) * 68f),
                    new Vector2(310f, 60f),
                    RowColor);

                _monthPanels.Add(cell.GetComponent<Image>());
                _monthCells.Add(CreateStretchText(
                    cell,
                    "Text",
                    string.Empty,
                    13f,
                    TextColor,
                    TextAlignmentOptions.Center));
            }

            CreateText(
                _calendarPage,
                "Environment Label",
                "Управление средой",
                15f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(0f, -242f),
                new Vector2(300f, 20f));

            CreateText(
                _calendarPage,
                "Time Label",
                "Время",
                13f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(0f, -268f),
                new Vector2(70f, 30f));
            BuildEnvironmentButton("Time Morning", "Утро 06", 78f, -268f, () => SetTimeOfDay(6f));
            BuildEnvironmentButton("Time Noon", "День 12", 228f, -268f, () => SetTimeOfDay(12f));
            BuildEnvironmentButton("Time Evening", "Вечер 18", 378f, -268f, () => SetTimeOfDay(18f));
            BuildEnvironmentButton("Time Night", "Ночь 00", 528f, -268f, () => SetTimeOfDay(0f));

            CreateText(
                _calendarPage,
                "Weather Label",
                "Погода",
                13f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(0f, -302f),
                new Vector2(70f, 30f));
            BuildEnvironmentButton("Weather Clear", "Ясно", 78f, -302f, () => SetWeather(FarmWeather.Clear));
            BuildEnvironmentButton("Weather Cloudy", "Облачно", 218f, -302f, () => SetWeather(FarmWeather.Cloudy));
            BuildEnvironmentButton("Weather Rain", "Дождь", 358f, -302f, () => SetWeather(FarmWeather.Rain));
            BuildEnvironmentButton("Weather Fog", "Туман", 498f, -302f, () => SetWeather(FarmWeather.Fog));
            BuildEnvironmentButton("Weather Snow", "Снег", 638f, -302f, () => SetWeather(FarmWeather.Snow));
            BuildEnvironmentButton("Weather Auto", "Авто", 778f, -302f, UseAutomaticWeather);

            CreateText(
                _calendarPage,
                "Season Label",
                "Сезон",
                13f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(0f, -336f),
                new Vector2(70f, 30f));
            BuildEnvironmentButton("Season Spring", "Весна", 78f, -336f, () => SetSeason(3));
            BuildEnvironmentButton("Season Summer", "Лето", 228f, -336f, () => SetSeason(6));
            BuildEnvironmentButton("Season Autumn", "Осень", 378f, -336f, () => SetSeason(9));
            BuildEnvironmentButton("Season Winter", "Зима", 528f, -336f, () => SetSeason(12));

            _environmentStatus = CreateText(
                _calendarPage,
                "Environment Status",
                string.Empty,
                13f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(690f, -336f),
                new Vector2(630f, 30f),
                true);

            CreateButton(
                _calendarPage,
                "Plus Hour",
                "+1 час (T)",
                new Vector2(0f, -372f),
                new Vector2(220f, 34f),
                () => AdvanceTime(1));

            CreateButton(
                _calendarPage,
                "Plus Day",
                "+1 день (Y)",
                new Vector2(240f, -372f),
                new Vector2(220f, 34f),
                () => AdvanceTime(24));

            CreateButton(
                _calendarPage,
                "Skip Maturity",
                "До созревания (N)",
                new Vector2(480f, -372f),
                new Vector2(290f, 34f),
                () => SkipToMaturity());

            _grantMoneyButton = CreateButton(
                _calendarPage,
                "Grant Money",
                "Выдать " + Format.Number(TestMoneyGrant) + " руб.",
                new Vector2(0f, -410f),
                new Vector2(300f, 34f),
                GrantMoney);

            CreateText(
                _calendarPage,
                "Money Hint",
                "Тест экономики: +" + Format.Number(TestMoneyGrant) + " руб. за нажатие.",
                13f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(320f, -414f),
                new Vector2(620f, 30f));

            _calendarStatus = CreateText(
                _calendarPage,
                "Status",
                _calendarNote,
                13f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(790f, -376f),
                new Vector2(530f, 30f),
                true);

            _calendarCrops = CreateText(
                _calendarPage,
                "Crops",
                string.Empty,
                15f,
                TextColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(0f, -448f),
                new Vector2(1320f, 200f),
                true);
        }

        private void BuildEnvironmentButton(
            string name,
            string label,
            float x,
            float y,
            Action onClick)
        {
            CreateButton(
                _calendarPage,
                name,
                label,
                new Vector2(x, y),
                new Vector2(132f, 30f),
                onClick);
        }

        /// <summary>Sets the time of day from the environment panel.</summary>
        public void SetTimeOfDay(float hour)
        {
            GameContext context = Game.Context;
            if (context == null || context.Clock == null)
            {
                return;
            }

            context.Clock.SetHour(hour);
            context.Environment?.RefreshNow();
            context.Fields?.RefreshVisuals();
            _calendarNote = "Время: " + context.Clock.ClockText
                            + " · " + context.Clock.TimeOfDayName + ".";
            context.UI?.Hud?.RefreshNow();
            RefreshCalendar();
        }

        /// <summary>Applies manual weather until automatic mode is selected.</summary>
        public void SetWeather(FarmWeather weather)
        {
            GameContext context = Game.Context;
            if (context == null || context.Environment == null)
            {
                return;
            }

            context.Environment.SetWeather(weather);
            _calendarNote = "Погода: " + context.Environment.WeatherName + " (вручную).";
            context.UI?.Hud?.RefreshNow();
            RefreshCalendar();
        }

        public void UseAutomaticWeather()
        {
            GameContext context = Game.Context;
            if (context == null || context.Environment == null)
            {
                return;
            }

            context.Environment.UseAutomaticWeather();
            _calendarNote = "Погода снова по сезону и календарю.";
            context.UI?.Hud?.RefreshNow();
            RefreshCalendar();
        }

        /// <summary>Switches the season by jumping to a representative month.</summary>
        public void SetSeason(int month)
        {
            GameContext context = Game.Context;
            if (context == null || context.Clock == null)
            {
                return;
            }

            context.Clock.SetMonth(month);
            context.Environment?.RefreshNow();
            context.Fields?.RefreshVisuals();
            _calendarNote = "Сезон: " + context.Clock.SeasonName
                            + " · " + GameClock.MonthTitleFor(context.Clock.Month) + ".";
            context.UI?.Hud?.RefreshNow();
            RefreshCalendar();
        }

        /// <summary>Adds test money from the environment panel button.</summary>
        public void GrantMoney()
        {
            GrantMoney(TestMoneyGrant);
        }

        /// <summary>Adds a positive test amount and reports the new balance.</summary>
        public void GrantMoney(int amount)
        {
            GameContext context = Game.Context;
            if (context == null || context.Wallet == null || amount <= 0)
            {
                return;
            }

            context.Wallet.Add(amount);
            _calendarNote = "Баланс +" + Format.Money(amount)
                            + " · всего " + Format.Money(context.Wallet.Money) + ".";
            context.UI?.Hud?.RefreshNow();
            context.UI?.Hud?.ShowToast("+" + Format.Money(amount));

            if (IsOpen && _current == GamePanel.Calendar)
            {
                RefreshCalendar();
            }
        }

        /// <summary>Advances the clock by a fixed number of hours from a button.</summary>
        public void AdvanceTime(int hours)
        {
            GameContext context = Game.Context;
            if (context == null || context.Clock == null)
            {
                return;
            }

            context.Clock.AdvanceHours(Mathf.Max(1, hours));
            _calendarNote = hours >= 24 ? "Время: +1 день" : "Время: +1 час";
            context.Fields?.RefreshVisuals();
            context.UI?.Hud?.RefreshNow();
            RefreshCalendar();
        }

        /// <summary>
        /// Fast-forwards the clock until the earliest sown crop matures. Winter
        /// (growth factor 0) is skipped a day at a time, so the wait is bounded
        /// by one year and never freezes the game.
        /// </summary>
        public int SkipToMaturity()
        {
            GameContext context = Game.Context;
            if (context == null || context.Clock == null || context.Fields == null)
            {
                return 0;
            }

            int total = 0;
            int guard = 0;
            int limit = 24 * 400;

            while (guard < limit)
            {
                int remaining = context.Fields.HoursToNextMaturity();
                if (remaining <= 0)
                {
                    break;
                }

                float factor = context.Clock.GrowthFactor;
                int step = factor <= 0.001f
                    ? 24
                    : Mathf.Clamp(Mathf.CeilToInt(remaining / factor), 1, 24);

                context.Clock.AdvanceHours(step);
                total += step;
                guard += step;
            }

            if (total > 0)
            {
                _calendarNote = "Пропущено " + total + " ч. до созревания.";
            }
            else
            {
                _calendarNote = context.Fields.HoursToNextMaturity() <= 0
                    ? "Нет незрелых посевов."
                    : "Рост остановлен: зима или погода.";
            }

            context.Fields.RefreshVisuals();
            context.UI?.Hud?.RefreshNow();
            context.UI?.Hud?.ShowToast(_calendarNote);

            if (IsOpen && _current == GamePanel.Calendar)
            {
                RefreshCalendar();
            }

            return total;
        }

        private void RefreshCalendar()
        {
            GameContext context = Game.Context;
            if (context == null || context.Clock == null)
            {
                return;
            }

            GameClock clock = context.Clock;
            _calendarHeader.text = clock.DateText
                                   + " · "
                                   + clock.SeasonName
                                   + " · рост ×"
                                   + Format.Decimal(clock.GrowthFactor, 1);

            for (int i = 0; i < _monthCells.Count; i++)
            {
                int month = i + 1;
                bool active = month == clock.Month;
                _monthCells[i].text = GameClock.MonthTitleFor(month)
                                      + "\n"
                                      + SeasonFor(month)
                                      + " · "
                                      + clock.DaysPerMonth
                                      + " дн.";
                _monthCells[i].color = active ? UITheme.Cream : TextColor;
                _monthPanels[i].color = active ? AccentColor : RowColor;
            }

            var builder = new StringBuilder();
            builder.AppendLine("<b>ОКНА ПОСЕВА И УБОРКИ</b>");
            if (context.Crops != null && context.Crops.Crops != null)
            {
                foreach (CropDefinition crop in context.Crops.Crops)
                {
                    if (crop == null)
                    {
                        continue;
                    }

                    builder.Append("<b>");
                    builder.Append(crop.DisplayName);
                    builder.Append("</b>: сев — ");
                    builder.Append(FormatMonths(crop.SowMonths));
                    builder.Append("; уборка — ");
                    builder.Append(FormatMonths(crop.HarvestMonths));
                    builder.AppendLine();
                }
            }

            builder.AppendLine();
            builder.Append("Один игровой час = ");
            builder.Append(Format.Decimal(clock.SecondsPerHour, 1));
            builder.Append(" реальных секунд. T — +1 час, Y — +1 день, N — до созревания.");
            _calendarCrops.text = builder.ToString();

            if (_environmentStatus != null)
            {
                EnvironmentSystem environment = context.Environment;
                _environmentStatus.text = environment != null
                    ? "Погода: " + environment.WeatherName
                      + (environment.WeatherOverrideActive ? " (вручную)" : " (авто)")
                      + " · Сезон: " + clock.SeasonName
                    : "Погода: — · Сезон: " + clock.SeasonName;
            }

            if (_calendarStatus != null)
            {
                _calendarStatus.text = _calendarNote;
            }
        }

        private static string FormatMonths(int[] months)
        {
            if (months == null || months.Length == 0)
            {
                return "—";
            }

            var builder = new StringBuilder();
            for (int i = 0; i < months.Length; i++)
            {
                if (i > 0)
                {
                    builder.Append(", ");
                }

                builder.Append(GameClock.MonthTitleFor(months[i]));
            }

            return builder.ToString();
        }

        private static string SeasonFor(int month)
        {
            if (month == 12 || month <= 2)
            {
                return "Зима";
            }

            if (month <= 5)
            {
                return "Весна";
            }

            return month <= 8 ? "Лето" : "Осень";
        }

        private void BuildHelpPage()
        {
            _helpPage = CreatePage("Help Page", GamePanel.Help);
            _helpText = CreateText(
                _helpPage,
                "Help Text",
                HelpContents(),
                17f,
                TextColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(0f, 0f),
                new Vector2(1320f, 620f),
                true);
        }

        private static string HelpContents()
        {
            var builder = new StringBuilder();
            builder.AppendLine("<b><color=#E0A050>ПЕШКОМ</color></b>");
            builder.AppendLine("W A S D — ходьба, Shift — бег, Q/E — поворот камеры, C — вернуть камеру.");
            builder.AppendLine("F — сесть в технику / выйти / продать урожай / открыть магазин.");
            builder.AppendLine("X — заправить и отремонтировать технику рядом. 1–4 — ручные инструменты, ЛКМ — работа.");
            builder.AppendLine("Ручные инструменты берут только клетку под курсором и только вплотную к фермеру.");
            builder.AppendLine("T — +1 час, Y — +1 день, N — до созревания. Колесо — зум, средняя кнопка — панорама.");
            builder.AppendLine();
            builder.AppendLine("<b><color=#E0A050>ТЕХНИКА</color></b>");
            builder.AppendLine("W/S — газ и назад, A/D — руль, Space — опустить/поднять орудие или жатку.");
            builder.AppendLine("G — сцепить или отцепить орудие/прицеп (сзади только одно). Сцепить можно только");
            builder.AppendLine("подъехав задом вплотную: подсказка показывает, сколько метров осталось до замка.");
            builder.AppendLine("V — культура сеялки. Прицепы и орудия стоят на дворе — подъезжайте задом и жмите G.");
            builder.AppendLine("U — выгрузить бункер комбайна в прицеп (подъедьте к прицепу), P — продать урожай из прицепа.");
            builder.AppendLine("Схема: намолотил бункер → U в прицеп → прицеп к зелёной точке → P или F; у баланса всплечёт «+N руб.».");
            builder.AppendLine();
            builder.AppendLine("<b><color=#E0A050>ЭКОНОМИКА И ИНТЕРФЕЙС</color></b>");
            builder.AppendLine("B — магазин техники, J — рынок, K — календарь, M — карта, L — рейтинг.");
            builder.AppendLine("В календаре также меняются время, погода и сезон; кнопка «Выдать 100 000 руб.» добавляет тестовые деньги.");
            builder.AppendLine("Рейтинг ферм показывает ботов, которые зарабатывают деньги, и баланс игрока; первое место по балансу — лучшее хозяйство.");
            builder.AppendLine("F1 — помощь, F3 — сохранения, F5 — быстрое сохранение, F9 — быстрая загрузка.");
            builder.AppendLine("H — скрыть или вернуть интерфейс: верхняя панель и спидометр остаются на экране.");
            builder.AppendLine("Esc — закрыть панель или открыть сохранения.");
            builder.AppendLine();
            builder.AppendLine("<b><color=#E0A050>СОВЕТЫ</color></b>");
            builder.AppendLine("Стартовый набор техники уже выдан. Магазин добавляет вторые тракторы, комбайны,");
            builder.AppendLine("прицепы и орудия — это удобно для больших полей и параллельной работы.");
            builder.AppendLine("Цены на зерно меняются каждый игровой день. Продавайте на пике и следите за прогнозом.");
            builder.AppendLine("Автосохранение пишется при смене дня и после крупных покупок; ручных слотов три.");
            return builder.ToString();
        }

        private void BuildMapPage()
        {
            _mapPage = CreatePage("Map Page", GamePanel.Map);

            _mapArea = CreatePanel(
                _mapPage,
                "Map Area",
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, -24f),
                new Vector2(900f, 560f),
                UITheme.GreenDark);

            _mapLegend = CreateText(
                _mapPage,
                "Legend",
                "СХЕМА\n\n"
                + "<color=#E0A050>■</color> поля A–D\n"
                + "<color=#705E3E>■</color> двор и постройки\n"
                + "<color=#F5F5F0>●</color> игрок\n"
                + "<color=#B2493A>●</color> трактор\n"
                + "<color=#3D6E9E>●</color> комбайн\n"
                + "<color=#478443>●</color> прицеп\n"
                + "<color=#3D8FA6>■</color> магазин\n"
                + "<color=#C9792F>■</color> точка продажи\n\n"
                + "Цвет поля показывает преобладающее состояние: стерня, вспашка или посевы.",
                16f,
                TextColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(930f, -24f),
                new Vector2(390f, 540f),
                true);
        }

        private void RefreshMap()
        {
            GameContext context = Game.Context;
            if (context == null || _mapArea == null)
            {
                return;
            }

            for (int i = 0; i < _mapMarkers.Count; i++)
            {
                RuntimeUtility.Destroy(_mapMarkers[i]);
            }

            _mapMarkers.Clear();

            if (context.Fields != null)
            {
                for (int i = 0; i < context.Fields.Fields.Count; i++)
                {
                    FieldGrid grid = context.Fields.Fields[i];
                    if (grid == null)
                    {
                        continue;
                    }

                    Color color = new Color(0.55f, 0.48f, 0.32f);
                    if (grid.CountSoil(SoilState.Sown) > 0)
                    {
                        color = new Color(0.28f, 0.52f, 0.24f);
                    }
                    else if (grid.CountSoil(SoilState.Plowed) > 0)
                    {
                        color = new Color(0.38f, 0.27f, 0.17f);
                    }

                    CreateMapRect(
                        "Field " + grid.Id,
                        grid.Center,
                        new Vector2(grid.Width, grid.Depth),
                        color,
                        grid.Id);
                }
            }

            CreateMapRect(
                "Farmstead",
                new Vector3(0f, 0f, -83f),
                new Vector2(64f, 50f),
                new Color(0.36f, 0.27f, 0.17f, 0.9f),
                string.Empty);

            if (context.SellPoint != null)
            {
                CreateMapMarker(context.SellPoint.transform.position, new Color(0.88f, 0.76f, 0.29f), 14f);
            }

            if (context.ShopPoint != null)
            {
                CreateMapMarker(
                    context.ShopPoint.transform.position,
                    new Color(0.35f, 0.75f, 0.88f),
                    14f);
            }

            if (context.Vehicles != null)
            {
                for (int i = 0; i < context.Vehicles.Tractors.Count; i++)
                {
                    VehicleController tractor = context.Vehicles.Tractors[i];
                    if (tractor != null)
                    {
                        CreateMapMarker(tractor.transform.position, new Color(0.88f, 0.35f, 0.29f), 12f);
                    }
                }

                for (int i = 0; i < context.Vehicles.Combines.Count; i++)
                {
                    VehicleController combine = context.Vehicles.Combines[i];
                    if (combine != null)
                    {
                        CreateMapMarker(combine.transform.position, new Color(0.29f, 0.56f, 0.88f), 12f);
                    }
                }

                for (int i = 0; i < context.Vehicles.Trailers.Count; i++)
                {
                    TrailerController trailer = context.Vehicles.Trailers[i];
                    if (trailer != null)
                    {
                        CreateMapMarker(trailer.transform.position, new Color(0.35f, 0.75f, 0.42f), 10f);
                    }
                }
            }

            Vector3 playerPosition = context.Player != null
                ? context.Player.transform.position
                : Vector3.zero;

            if (context.Vehicles != null && context.Vehicles.ActiveVehicle != null)
            {
                playerPosition = context.Vehicles.ActiveVehicle.transform.position;
            }

            CreateMapMarker(playerPosition, new Color(0.96f, 0.96f, 0.94f), 16f);
        }

        private void CreateMapRect(
            string name,
            Vector3 worldCenter,
            Vector2 worldSize,
            Color color,
            string label)
        {
            const float minX = -130f;
            const float maxX = 110f;
            const float minZ = -115f;
            const float maxZ = 125f;
            const float mapWidth = 900f;
            const float mapHeight = 560f;

            Vector2 point = new Vector2(
                Mathf.InverseLerp(minX, maxX, worldCenter.x) * mapWidth,
                (1f - Mathf.InverseLerp(minZ, maxZ, worldCenter.z)) * mapHeight);
            Vector2 size = new Vector2(
                Mathf.Max(4f, worldSize.x / (maxX - minX) * mapWidth),
                Mathf.Max(4f, worldSize.y / (maxZ - minZ) * mapHeight));

            RectTransform rect = CreatePanel(
                _mapArea,
                name,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0.5f, 0.5f),
                new Vector2(point.x, -point.y),
                size,
                color);
            _mapMarkers.Add(rect.gameObject);

            if (!string.IsNullOrEmpty(label))
            {
                CreateStretchText(rect, "Label", label, 14f, UITheme.Cream, TextAlignmentOptions.Center);
            }
        }

        private void CreateMapMarker(Vector3 worldPosition, Color color, float size)
        {
            const float minX = -130f;
            const float maxX = 110f;
            const float minZ = -115f;
            const float maxZ = 125f;

            Vector2 point = new Vector2(
                Mathf.InverseLerp(minX, maxX, worldPosition.x) * 900f,
                (1f - Mathf.InverseLerp(minZ, maxZ, worldPosition.z)) * 560f);

            RectTransform marker = CreatePanel(
                _mapArea,
                "Marker",
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0.5f, 0.5f),
                new Vector2(point.x, -point.y),
                new Vector2(size, size),
                color);
            _mapMarkers.Add(marker.gameObject);
        }

        private void BuildSavesPage()
        {
            _savesPage = CreatePage("Saves Page", GamePanel.Saves);

            _savesPath = CreateText(
                _savesPage,
                "Path",
                string.Empty,
                14f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(0f, 0f),
                new Vector2(1320f, 22f));

            for (int i = 0; i < 4; i++)
            {
                int slot = i;
                bool auto = slot == SaveSystem.AutoSlot;

                RectTransform row = CreatePanel(
                    _savesPage,
                    "Save Row " + slot,
                    new Vector2(0f, 1f),
                    new Vector2(0f, 1f),
                    new Vector2(0f, 1f),
                    new Vector2(0f, -38f - i * 142f),
                    new Vector2(1320f, 126f),
                    i % 2 == 0 ? RowColor : RowAltColor);

                CreateText(
                    row,
                    "Name",
                    auto ? "Автосохранение" : "Слот " + slot,
                    20f,
                    AccentColor,
                    TextAlignmentOptions.TopLeft,
                    new Vector2(16f, -10f),
                    new Vector2(300f, 26f));

                TextMeshProUGUI summary = CreateText(
                    row,
                    "Summary",
                    "пусто",
                    16f,
                    TextColor,
                    TextAlignmentOptions.TopLeft,
                    new Vector2(16f, -42f),
                    new Vector2(760f, 26f));

                TextMeshProUGUI date = CreateText(
                    row,
                    "Date",
                    string.Empty,
                    14f,
                    MutedColor,
                    TextAlignmentOptions.TopLeft,
                    new Vector2(16f, -74f),
                    new Vector2(760f, 22f));

                Button save = CreateButton(
                    row,
                    "Save",
                    auto ? "Записать" : "Сохранить",
                    new Vector2(820f, -42f),
                    new Vector2(150f, 42f),
                    () => SaveSlot(slot));

                Button load = CreateButton(
                    row,
                    "Load",
                    "Загрузить",
                    new Vector2(982f, -42f),
                    new Vector2(150f, 42f),
                    () => LoadSlot(slot));

                Button delete = CreateButton(
                    row,
                    "Delete",
                    "Удалить",
                    new Vector2(1144f, -42f),
                    new Vector2(150f, 42f),
                    () => DeleteSlot(slot));

                if (auto)
                {
                    delete.interactable = false;
                }

                _saveRows.Add(new SaveRow
                {
                    Slot = slot,
                    Summary = summary,
                    Date = date,
                    Save = save,
                    Load = load,
                    Delete = delete
                });
            }
        }

        private void BuildRatingPage()
        {
            _ratingPage = CreatePage("Rating Page", GamePanel.Rating);

            CreateText(
                _ratingPage,
                "Title",
                "РЕЙТИНГ ФЕРМ",
                24f,
                AccentColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(24f, -14f),
                new Vector2(1320f, 30f));

            _ratingStatus = CreateText(
                _ratingPage,
                "Status",
                string.Empty,
                14f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(24f, -48f),
                new Vector2(1320f, 22f),
                true);

            CreateText(
                _ratingPage,
                "Note",
                "Боты зарабатывают деньги за сезон. Чтобы занять 1 место по балансу — станьте лучшими.",
                13f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(24f, -76f),
                new Vector2(1320f, 24f),
                true);

            GameContext context = Game.Context;
            int botCount = context != null && context.Rating != null
                              ? context.Rating.Bots.Count
                              : 5;
            int rowCount = botCount + 1;
            for (int i = 0; i < rowCount; i++)
            {
                _ratingRows.Add(CreateText(
                    _ratingPage,
                    "Rank Row " + i,
                    string.Empty,
                    16f,
                    TextColor,
                    TextAlignmentOptions.TopLeft,
                    new Vector2(24f, -112f - i * 44f),
                    new Vector2(1320f, 34f),
                    true));
            }

            _ratingFooter = CreateText(
                _ratingPage,
                "Footer",
                string.Empty,
                12f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(24f, -112f - rowCount * 44f - 16f),
                new Vector2(1320f, 20f),
                true);
        }

        private void SaveSlot(int slot)
        {
            GameContext context = Game.Context;
            if (context == null || context.SaveManager == null)
            {
                return;
            }

            if (slot == SaveSystem.AutoSlot)
            {
                context.SaveManager.RequestAutoSave();
            }
            else
            {
                context.SaveManager.Save(slot);
            }

            RefreshSaves();
        }

        private void LoadSlot(int slot)
        {
            GameContext context = Game.Context;
            if (context == null || context.SaveManager == null)
            {
                return;
            }

            if (context.SaveManager.Load(slot))
            {
                RefreshAll();
                RefreshSaves();
            }
        }

        private void DeleteSlot(int slot)
        {
            if (slot == SaveSystem.AutoSlot)
            {
                return;
            }

            SaveSystem.Delete(slot);
            RefreshSaves();
        }

        private void RefreshRating()
        {
            GameContext context = Game.Context;
            if (context == null || context.Rating == null || _ratingPage == null)
            {
                return;
            }

            List<FarmRatingEntry> standings = context.Rating.GetStandings();
            for (int i = 0; i < _ratingRows.Count; i++)
            {
                if (i >= standings.Count)
                {
                    _ratingRows[i].text = string.Empty;
                    continue;
                }

                FarmRatingEntry entry = standings[i];
                _ratingRows[i].text = entry.Rank.ToString("00")
                                     + ".  "
                                     + entry.Name
                                     + "  ·  "
                                     + Format.Money(entry.Balance);
                _ratingRows[i].color = entry.IsPlayer ? AccentColor : TextColor;
            }

            int playerRank = context.Rating.GetPlayerRank();
            string leaderName = standings.Count > 0 ? standings[0].Name : "—";
            int leaderBalance = standings.Count > 0 ? standings[0].Balance : 0;

            _ratingStatus.text = "Место " + playerRank + " из " + standings.Count
                                 + " · баланс: " + Format.Money(context.Rating.GetPlayerBalance());
            _ratingFooter.text = context.Rating.IsPlayerFirst
                                     ? "Вы в лидерах!"
                                     : "Ближайший соперник: " + leaderName + " · "
                                       + Format.Money(leaderBalance) + " руб. — заработайте, чтобы занять 1 место.";
        }

        private void RefreshSaves()
        {
            if (_savesPath != null)
            {
                _savesPath.text = "Папка сохранений: " + SaveSystem.RootDirectory;
            }

            for (int i = 0; i < _saveRows.Count; i++)
            {
                SaveRow row = _saveRows[i];
                SaveSlotInfo info = SaveSystem.GetInfo(row.Slot);
                row.Summary.text = info.Exists ? info.Summary : "пусто";
                row.Date.text = info.Exists && !string.IsNullOrEmpty(info.SavedAt)
                    ? "Записано: " + info.SavedAt
                    : "Нет файла";
                row.Load.interactable = info.Exists;
                row.Delete.interactable = info.Exists && row.Slot != SaveSystem.AutoSlot;
            }
        }

        private void Update()
        {
            GameContext context = Game.Context;
            if (context == null)
            {
                return;
            }

            if (context.UI != null && context.UI.Menu != null && context.UI.Menu.IsOpen)
            {
                return;
            }

            if (IsOpen)
            {
                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    Close();
                    return;
                }

                if (Input.GetKeyDown(KeyCode.F5))
                {
                    context.SaveManager?.QuickSave();
                    RefreshSaves();
                }

                if (Input.GetKeyDown(KeyCode.F9))
                {
                    context.SaveManager?.QuickLoad();
                    RefreshAll();
                    RefreshSaves();
                }

                _refreshTimer -= Time.unscaledDeltaTime;
                if (_refreshTimer <= 0f)
                {
                    _refreshTimer = 0.5f;
                    RefreshCurrent();
                }

                return;
            }

            if (Input.GetKeyDown(KeyCode.B))
            {
                Show(GamePanel.Shop);
            }
            else if (Input.GetKeyDown(KeyCode.J))
            {
                Show(GamePanel.Market);
            }
            else if (Input.GetKeyDown(KeyCode.K))
            {
                Show(GamePanel.Calendar);
            }
            else if (Input.GetKeyDown(KeyCode.F1))
            {
                Show(GamePanel.Help);
            }
            else if (Input.GetKeyDown(KeyCode.M))
            {
                Show(GamePanel.Map);
            }
            else if (Input.GetKeyDown(KeyCode.F3) || Input.GetKeyDown(KeyCode.Escape))
            {
                Show(GamePanel.Saves);
            }
            else if (Input.GetKeyDown(KeyCode.L))
            {
                Show(GamePanel.Rating);
            }
            else if (Input.GetKeyDown(KeyCode.F5))
            {
                context.SaveManager?.QuickSave();
            }
            else if (Input.GetKeyDown(KeyCode.F9))
            {
                context.SaveManager?.QuickLoad();
            }
            else if (Input.GetKeyDown(KeyCode.N))
            {
                SkipToMaturity();
            }
        }

        public void OpenShop()
        {
            Show(GamePanel.Shop);
        }

        public void OpenMarket()
        {
            Show(GamePanel.Market);
        }

        public void OpenCalendar()
        {
            Show(GamePanel.Calendar);
        }

        public void OpenHelp()
        {
            Show(GamePanel.Help);
        }

        public void OpenMap()
        {
            Show(GamePanel.Map);
        }

        public void OpenSaves()
        {
            Show(GamePanel.Saves);
        }

        public void OpenRating()
        {
            Show(GamePanel.Rating);
        }

        public void Show(GamePanel panel)
        {
            if (panel == GamePanel.None)
            {
                Close();
                return;
            }

            GameContext context = Game.Context;
            if (context == null)
            {
                return;
            }

            if (!IsOpen)
            {
                _savedTimeScale = context.Clock != null ? context.Clock.TimeScale : 1f;
                _paused = true;
            }

            transform.SetAsLastSibling();
            if (context.UI.Hud != null)
            {
                context.UI.Hud.gameObject.SetActive(false);
            }

            _current = panel;
            _overlay.SetActive(true);
            _title.text = PanelTitle(panel);

            foreach (KeyValuePair<GamePanel, RectTransform> pair in _pages)
            {
                pair.Value.gameObject.SetActive(pair.Key == panel);
            }

            UpdateTabs();
            ApplyPause();
            _refreshTimer = 0.5f;
            RefreshCurrent();
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            _overlay.SetActive(false);
            _current = GamePanel.None;

            GameContext context = Game.Context;
            if (context != null && context.UI != null && context.UI.Hud != null)
            {
                context.UI.Hud.gameObject.SetActive(true);
                context.UI.Hud.RefreshNow();
            }

            if (_paused)
            {
                if (context != null && context.Clock != null)
                {
                    context.Clock.TimeScale = _savedTimeScale;
                }

                _paused = false;
            }
        }

        public void RefreshAll()
        {
            if (!IsOpen)
            {
                return;
            }

            GameContext context = Game.Context;
            if (_paused
                && context != null
                && context.Clock != null
                && context.Clock.TimeScale > 0f)
            {
                // A load while this panel is open may have changed the game speed.
                _savedTimeScale = context.Clock.TimeScale;
            }

            ApplyPause();
            RefreshCurrent();
            RefreshSaves();
        }

        private void ApplyPause()
        {
            if (!_paused)
            {
                return;
            }

            GameContext context = Game.Context;
            if (context != null && context.Clock != null)
            {
                context.Clock.TimeScale = 0f;
            }
        }

        private void RefreshCurrent()
        {
            switch (_current)
            {
                case GamePanel.Shop:
                    RefreshShop();
                    break;

                case GamePanel.Market:
                    RefreshMarket();
                    break;

                case GamePanel.Calendar:
                    RefreshCalendar();
                    break;

                case GamePanel.Map:
                    RefreshMap();
                    break;

                case GamePanel.Saves:
                    RefreshSaves();
                    break;

                case GamePanel.Rating:
                    RefreshRating();
                    break;
            }
        }

        private void UpdateTabs()
        {
            foreach (KeyValuePair<GamePanel, Button> pair in _tabs)
            {
                bool active = pair.Key == _current;
                Image image = pair.Value.targetGraphic as Image;
                if (image != null)
                {
                    image.color = active ? AccentColor : UITheme.PaperDeep;
                }

                TextMeshProUGUI label = pair.Value.GetComponentInChildren<TextMeshProUGUI>();
                if (label != null)
                {
                    label.color = active ? UITheme.Cream : TextColor;
                }
            }
        }

        private static RectTransform CreatePanel(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPosition,
            Vector2 size,
            Color color)
        {
            bool shadow = color.a > 0.9f && size.x >= 100f && size.y >= 30f;
            Image image = UITheme.CreateImage(
                parent,
                name,
                anchorMin,
                anchorMax,
                pivot,
                anchoredPosition,
                size,
                color,
                true,
                shadow);
            return image.rectTransform;
        }

        private static TextMeshProUGUI CreateText(
            Transform parent,
            string name,
            string text,
            float size,
            Color color,
            TextAlignmentOptions alignment,
            Vector2 anchoredPosition,
            Vector2 sizeDelta,
            bool wrap = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = sizeDelta;

            var tmp = go.GetComponent<TextMeshProUGUI>();
            TMP_FontAsset font = TMPFontProvider.Font;
            if (font != null)
            {
                tmp.font = font;
                if (font.material != null)
                {
                    tmp.fontSharedMaterial = font.material;
                }
            }

            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static TextMeshProUGUI CreateStretchText(
            Transform parent,
            string name,
            string text,
            float size,
            Color color,
            TextAlignmentOptions alignment)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(10f, 4f);
            rect.offsetMax = new Vector2(-10f, -4f);

            var tmp = go.GetComponent<TextMeshProUGUI>();
            TMP_FontAsset font = TMPFontProvider.Font;
            if (font != null)
            {
                tmp.font = font;
                if (font.material != null)
                {
                    tmp.fontSharedMaterial = font.material;
                }
            }

            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Button CreateButton(
            Transform parent,
            string name,
            string label,
            Vector2 anchoredPosition,
            Vector2 size,
            Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;

            var image = go.GetComponent<Image>();
            UITheme.StyleButton(image, true);
            image.raycastTarget = true;

            var button = go.GetComponent<Button>();
            button.targetGraphic = image;

            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.05f, 1.05f, 1.05f, 1f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.72f, 0.72f, 0.68f, 0.55f);
            colors.colorMultiplier = 1f;
            button.colors = colors;

            if (onClick != null)
            {
                button.onClick.AddListener(() => onClick());
            }

            TextMeshProUGUI text = CreateStretchText(
                rect,
                "Label",
                label,
                16f,
                UITheme.Cream,
                TextAlignmentOptions.Center);
            text.raycastTarget = false;
            return button;
        }
    }
}
