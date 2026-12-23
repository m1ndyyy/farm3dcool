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
        Rating = 7,
        Service = 8,
        Finance = 9,
        Warehouse = 10
    }

    /// <summary>
    /// Stage 6 full-screen panels: machinery shop, grain market, land, credit
    /// and the financial report, plus the calendar, help, map, saves, rating
    /// and service station pages. Built entirely from code with the shared
    /// dark graphite theme.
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

        private const float WindowWidth = 1656f;
        private const float WindowHeight = 820f;
        private const float ContentWidth = 1352f;
        private const float ContentHeight = 650f;
        private const int TestMoneyGrant = 100000;

        private sealed class ShopRow
        {
            public MachineDefinition Definition;
            public Button Buy;
            public TextMeshProUGUI BuyLabel;
        }

        private sealed class LandRow
        {
            public string FieldId;
            public RectTransform Root;
            public TextMeshProUGUI Name;
            public TextMeshProUGUI Details;
            public TextMeshProUGUI Status;
            public Button Buy;
            public TextMeshProUGUI BuyLabel;
        }

        private sealed class MarketRow
        {
            public CropDefinition Crop;
            public TextMeshProUGUI BasePrice;
            public TextMeshProUGUI FarmPrice;
            public TextMeshProUGUI ElevatorPrice;
            public TextMeshProUGUI MillPrice;
            public TextMeshProUGUI Trend;
            public Image TrendIcon;
            public TextMeshProUGUI History;
            public TextMeshProUGUI Forecast;
        }

        private sealed class WarehouseRow
        {
            public CropDefinition Crop;
            public TextMeshProUGUI Stored;
            public TextMeshProUGUI Cargo;
            public Button Deposit;
            public Button Withdraw;
        }

        private sealed class SaveRow
        {
            public int Slot;
            public Image Background;
            public TextMeshProUGUI Name;
            public TextMeshProUGUI Version;
            public TextMeshProUGUI Summary;
            public TextMeshProUGUI Details;
            public TextMeshProUGUI Date;
            public Button Save;
            public TextMeshProUGUI SaveLabel;
            public Button Load;
            public TextMeshProUGUI LoadLabel;
            public Button Delete;
            public TextMeshProUGUI DeleteLabel;
            public Button Quick;
            public TextMeshProUGUI QuickLabel;
        }

        private sealed class ServiceRow
        {
            public VehicleController Vehicle;
            public RectTransform Root;
            public TextMeshProUGUI Name;
            public TextMeshProUGUI Details;
            public Button Refuel;
            public TextMeshProUGUI RefuelLabel;
            public Button Repair;
            public TextMeshProUGUI RepairLabel;
            public Button Full;
            public TextMeshProUGUI FullLabel;
        }

        private GameObject _overlay;
        private RectTransform _window;
        private RectTransform _content;
        private TextMeshProUGUI _title;
        private TextMeshProUGUI _balance;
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
        private TextMeshProUGUI _drawResult;
        private Button _drawButton;
        private float _drawEnd;
        private const float SpinSeconds = 3.8f;
        private const float FlipSeconds = 1.15f;
        private float _revealEnd;
        private bool _flip;
        private readonly Image[] _sparks = new Image[24];
        private const int StopIndex = 33;
        private int _lastTick;
        private TextMeshProUGUI _drawOdds, _drawLabel;
        private readonly Image[] _cards = new Image[9];
        private readonly TextMeshProUGUI[] _values = new TextMeshProUGUI[9];
        private readonly int[] _reel = new int[StopIndex + 5];
        private static readonly Color[] PrizeColors = {
            new Color(.22f,.52f,.67f), new Color(.21f,.76f,.55f), new Color(.73f,.45f,1f),
            new Color(1f,.73f,.23f), new Color(.78f,1f,.19f)
        };
        private static readonly string[] PrizeNames = {
            "300 руб.", "1 000 руб.", "3 000 руб.", "15 000 руб.", "Техника"
        };
        private readonly List<ShopRow> _shopRows = new List<ShopRow>();
        private RectTransform _marketPage;
        private ScrollRect _marketScroll;
        private TextMeshProUGUI _marketSummary;
        private TextMeshProUGUI _marketPoints;
        private readonly List<MarketRow> _marketRows = new List<MarketRow>();
        private RectTransform _warehousePage;
        private ScrollRect _warehouseScroll;
        private TextMeshProUGUI _warehouseSummary;
        private TextMeshProUGUI _warehouseStatus;
        private Button _warehouseDepositAll;
        private Button _warehouseFillCargo;
        private readonly List<WarehouseRow> _warehouseRows = new List<WarehouseRow>();
        private string _warehouseMessage = string.Empty;
        private float _warehouseMessageUntil;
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
        private CanvasGroup _interfaceGroup;
        private bool _interfaceHidden;
        private RectTransform _mapPage;
        private RectTransform _mapArea;
        private readonly List<GameObject> _mapMarkers = new List<GameObject>();
        private RectTransform _savesPage;
        private TextMeshProUGUI _savesHint;
        private TextMeshProUGUI _savesHeader;
        private Button _autosaveToggle;
        private TextMeshProUGUI _autosaveLabel;
        private Button _autosaveNow;
        private readonly List<SaveRow> _saveRows = new List<SaveRow>();
        private int _pendingSaveSlot = -1;
        private int _pendingLoadSlot = -1;
        private int _pendingDeleteSlot = -1;
        private float _pendingSaveUntil;
        private float _pendingLoadUntil;
        private float _pendingDeleteUntil;
        private RectTransform _ratingPage;
        private TextMeshProUGUI _ratingStatus;
        private TextMeshProUGUI _ratingFooter;
        private readonly List<TextMeshProUGUI> _ratingRows = new List<TextMeshProUGUI>();
        private RectTransform _servicePage;
        private TextMeshProUGUI _serviceStatus;
        private TextMeshProUGUI _serviceEmpty;
        private readonly List<ServiceRow> _serviceRows = new List<ServiceRow>();
        private RectTransform _financePage;
        private TextMeshProUGUI _financeSummary;
        private TextMeshProUGUI _financeLoanDetails;
        private TextMeshProUGUI _financeLoanStatus;
        private TextMeshProUGUI _financeDays;
        private TextMeshProUGUI _financeBreakdown;
        private TextMeshProUGUI _financeStatus;
        private Button _borrow10;
        private Button _borrow25;
        private Button _borrow50;
        private Button _repay10;
        private Button _repayAll;
        private TextMeshProUGUI _repayAllLabel;
        private readonly List<LandRow> _landRows = new List<LandRow>();

        public bool IsOpen => _overlay != null && _overlay.activeSelf;
        public GamePanel Current => _current;
        public bool InterfaceHidden => _interfaceHidden;
        public float CanvasAlpha => _interfaceGroup != null ? _interfaceGroup.alpha : 1f;
        public string HelpText => _helpText != null ? _helpText.text : string.Empty;
        public string EnvironmentStatusText =>
            _environmentStatus != null ? _environmentStatus.text : string.Empty;
        public bool EnvironmentControlsReady =>
            _environmentStatus != null && _monthCells.Count == 12 && _grantMoneyButton != null;
        public bool FinanceReady =>
            _financeSummary != null && _financeDays != null && _landRows.Count == 2 && _borrow10 != null;
        public string FinanceSummaryText =>
            _financeSummary != null ? _financeSummary.text : string.Empty;
        public bool MarketScrollReady => ScrollReady(_marketScroll);
        public bool WarehouseScrollReady => ScrollReady(_warehouseScroll);
        public bool SaveScreenReady =>
            _savesPage != null
            && _savesHint != null
            && _savesHeader != null
            && _autosaveToggle != null
            && _autosaveNow != null
            && _saveRows.Count == 4
            && _saveRows[0].Details != null
            && _saveRows[0].LoadLabel != null
            && _saveRows[0].Quick != null
            && _saveRows[3].QuickLabel != null;

        public static GamePanels Create(Transform parent)
        {
            var go = new GameObject(
                "Game Panels",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasGroup),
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

            _interfaceGroup = GetComponent<CanvasGroup>();
            if (_interfaceGroup == null)
            {
                _interfaceGroup = gameObject.AddComponent<CanvasGroup>();
            }

            BuildOverlay();
            BuildShopPage();
            BuildMarketPage();
            BuildWarehousePage();
            BuildFinancePage();
            BuildServicePage();
            BuildCalendarPage();
            BuildHelpPage();
            BuildMapPage();
            BuildSavesPage();
            BuildRatingPage();
            UpdateTabs();

            _overlay.SetActive(false);
            ApplyInterfaceVisibility();
        }

        /// <summary>
        /// F4 visibility for the panel layer. The overlay, current page and
        /// pause state stay untouched; only the canvas group is faded out so
        /// restoring brings the same page back.
        /// </summary>
        public void SetInterfaceHidden(bool hidden)
        {
            _interfaceHidden = hidden;
            ApplyInterfaceVisibility();
        }

        private void ApplyInterfaceVisibility()
        {
            if (_interfaceGroup == null)
            {
                _interfaceGroup = GetComponent<CanvasGroup>();
            }

            if (_interfaceGroup == null)
            {
                return;
            }

            _interfaceGroup.alpha = _interfaceHidden ? 0f : 1f;
            _interfaceGroup.interactable = !_interfaceHidden;
            _interfaceGroup.blocksRaycasts = !_interfaceHidden;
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

            var top = new Vector2(0, 1);
            var rail = CreatePanel(_window, "Navigation", top, top, top, new Vector2(10,-10),
                new Vector2(244,800), UITheme.GreenDark);
            CreateIcon(rail, "Emblem", FarmIcon.Wheat, new Vector2(21,-24),38,top);
            CreateText(rail,"Brand","FARM<color=#FFCD66>3D</color>",28,UITheme.Cream,
                TextAlignmentOptions.Left,new Vector2(70,-21),new Vector2(166,44)).fontStyle = FontStyles.Bold;
            _title = CreateText(_window,"Title","",32,TextColor,TextAlignmentOptions.Left,
                new Vector2(282,-18),new Vector2(835,56));
            _title.fontStyle = FontStyles.Bold;
            CreateIcon(_window,"Balance icon",FarmIcon.Coin,new Vector2(1214,-31),30,top);
            _balance = CreateText(_window,"Wallet","",22,UITheme.OrangeLight,TextAlignmentOptions.Left,
                new Vector2(1254,-20),new Vector2(255,52));
            CreateButton(_window,"Close","Закрыть   Esc",new Vector2(1482,-24),new Vector2(145,44),Close)
                .GetComponent<Image>().color = UITheme.PaperDeep;
            CreatePanel(_window,"Divider",top,top,top,new Vector2(282,-87),new Vector2(1345,2),UITheme.PaperDeep);
            var keys = new[] { "B", "J", "I", "O", "K", "M", "F3", "F1", "L", "X" };
            var tabs = new[]
            {
                GamePanel.Shop,
                GamePanel.Market,
                GamePanel.Warehouse,
                GamePanel.Finance,
                GamePanel.Calendar,
                GamePanel.Map,
                GamePanel.Saves,
                GamePanel.Help,
                GamePanel.Rating,
                GamePanel.Service
            };

            for (int i = 0; i < tabs.Length; i++)
            {
                GamePanel panel = tabs[i];
                Button button = CreateButton(rail,"Tab " + panel,TabLabel(panel),
                    new Vector2(10,-94 - i * 61),new Vector2(224,54),() => Show(panel),TabIcon(panel));
                var label = button.GetComponentInChildren<TextMeshProUGUI>();
                label.fontSize = 18;
                label.alignment = TextAlignmentOptions.Left;
                label.rectTransform.offsetMin = new Vector2(46,4);
                CreateText(button.transform,"Shortcut",keys[i],15,UITheme.InkSoft,TextAlignmentOptions.Right,
                    new Vector2(175,-3),new Vector2(34,48));
                _tabs[panel] = button;
            }

            _content = CreatePanel(
                _window,
                "Content",
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(282f, -108f),
                new Vector2(ContentWidth, ContentHeight),
                new Color(0f, 0f, 0f, 0f));

            CreateText(rail,"Pause","Время на паузе",16,UITheme.GreenLight,TextAlignmentOptions.Left,
                new Vector2(24,-739),new Vector2(202,40));
        }

        private static string TabLabel(GamePanel panel)
        {
            switch (panel)
            {
                case GamePanel.Shop:
                    return "Магазин";
                case GamePanel.Market:
                    return "Рынок";
                case GamePanel.Warehouse:
                    return "Склад";
                case GamePanel.Finance:
                    return "Финансы";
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
                case GamePanel.Service:
                    return "СТО";
                default:
                    return "—";
            }
        }

        private static FarmIcon TabIcon(GamePanel panel)
        {
            switch (panel)
            {
                case GamePanel.Shop:
                    return FarmIcon.Tractor;
                case GamePanel.Market:
                    return FarmIcon.Wheat;
                case GamePanel.Warehouse:
                    return FarmIcon.Silo;
                case GamePanel.Finance:
                    return FarmIcon.Coin;
                case GamePanel.Calendar:
                    return FarmIcon.Calendar;
                case GamePanel.Map:
                    return FarmIcon.MapPin;
                case GamePanel.Saves:
                    return FarmIcon.Save;
                case GamePanel.Help:
                    return FarmIcon.Help;
                case GamePanel.Rating:
                    return FarmIcon.ArrowUp;
                case GamePanel.Service:
                    return FarmIcon.Wrench;
                default:
                    return FarmIcon.Gear;
            }
        }

        private static FarmIcon CropIcon(string id)
        {
            switch (id)
            {
                case "barley": return FarmIcon.Barley;
                case "oats": return FarmIcon.Oats;
                case "sorghum": return FarmIcon.Sorghum;
                case "sunflower": return FarmIcon.Sunflower;
                case "soy": return FarmIcon.Soy;
                case "beet": return FarmIcon.Beet;
                case "corn":
                    return FarmIcon.Corn;
                case "canola":
                    return FarmIcon.Canola;
                case "grass":
                    return FarmIcon.Potato;
                default:
                    return FarmIcon.Wheat;
            }
        }

        private static string PanelTitle(GamePanel panel)
        {
            switch (panel)
            {
                case GamePanel.Shop:
                    return "Магазин техники";
                case GamePanel.Market:
                    return "Рынок урожая";
                case GamePanel.Warehouse:
                    return "Зернохранилище";
                case GamePanel.Finance:
                    return "Финансы и земля";
                case GamePanel.Calendar:
                    return "Время, погода и сезон";
                case GamePanel.Map:
                    return "Карта фермы";
                case GamePanel.Saves:
                    return "Сохранения";
                case GamePanel.Help:
                    return "Помощь";
                case GamePanel.Rating:
                    return "Рейтинг ферм";
                case GamePanel.Service:
                    return "Обслуживание техники";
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
                "Доставка в свободный ангар. По одной машине каждой модели. При обмене вернём 50% цены старой техники.",
                15f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(0f, 0f),
                new Vector2(1320f, 24f));

            MachineCatalog catalog = MachineCatalog.Load();
            int machineCount = catalog != null && catalog.Machines != null
                ? catalog.Machines.Length
                : 0;

            var top = new Vector2(0,1);
            RectTransform draw = CreatePanel(_shopPage, "Garage draw", top, top, top,
                new Vector2(0,-29), new Vector2(1320,165), new Color(.055f,.115f,.135f));
            CreateText(draw, "Title", "ГАРАЖ", 21, PrizeColors[4],
                TextAlignmentOptions.TopLeft, new Vector2(19,-10), new Vector2(200,30));
            _drawOdds = CreateText(draw, "Odds", "", 16, Color.white,
                TextAlignmentOptions.TopLeft, new Vector2(208,-13), new Vector2(1090,26));
            var strip = CreatePanel(draw, "Reel", top, top, top, new Vector2(16,-43),
                new Vector2(1016,103), new Color(.032f,.08f,.095f));
            strip.gameObject.AddComponent<RectMask2D>();
            for (int i=0; i<_cards.Length; i++)
            {
                var card = CreatePanel(strip, "Card", top, top, new Vector2(.5f,.5f),
                    Vector2.zero, new Vector2(152,78), Color.white);
                _cards[i] = card.GetComponent<Image>();
                _values[i] = CreateText(card,"Reward","",18,Color.white,TextAlignmentOptions.Center,
                    Vector2.zero,card.sizeDelta);
            }
            foreach (int y in new[] {-40,-137})
                CreatePanel(draw,"Pointer",top,top,top,new Vector2(520,y),new Vector2(8,12),PrizeColors[3]);
            for (int i = 0; i < _sparks.Length; i++)
            {
                var spark = CreatePanel(draw, "Spark", top, top, new Vector2(.5f,.5f),
                    new Vector2(524,-94), new Vector2(9,4), Color.white);
                _sparks[i] = spark.GetComponent<Image>();
                _sparks[i].raycastTarget = false;
                _sparks[i].enabled = false;
            }
            _drawResult = CreateText(draw, "Prize", "", 17, Color.white,
                TextAlignmentOptions.Center, new Vector2(1040,-41), new Vector2(270,48));
            _drawButton = CreateButton(draw, "Spin", "Крутить · " + Format.Money(ShopSystem.DrawPrice),
                new Vector2(1054,-95), new Vector2(242,48), Spin);
            _drawLabel = _drawButton.GetComponentInChildren<TextMeshProUGUI>();
            FillReel();

            CreateScrollList(
                _shopPage,
                "Shop Scroll",
                new Vector2(0f, -207f),
                new Vector2(ContentWidth, 381f),
                6f + ((machineCount + 1) / 2) * 125f,
                out RectTransform shopRows);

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
                        shopRows,
                        "Shop Row " + definition.Id,
                        new Vector2(0f, 1f),
                        new Vector2(0f, 1f),
                        new Vector2(0f, 1f),
                        new Vector2((i % 2) * 666f, -6f - (i / 2) * 125f),
                        new Vector2(656f, 115f),
                        RowColor);

                    Texture2D thumbnail = Resources.Load<Texture2D>("UI/Machines/" + definition.Id);
                    if (thumbnail != null)
                    {
                        var preview = new GameObject("Preview", typeof(RectTransform), typeof(RawImage))
                            .GetComponent<RawImage>();
                        preview.transform.SetParent(row, false);
                        preview.texture = thumbnail;
                        preview.raycastTarget = false;
                        var rect = preview.rectTransform;
                        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 0.5f);
                        rect.anchoredPosition = new Vector2(6, 0);
                        rect.sizeDelta = new Vector2(136, 85);
                    }

                    CreateText(row, "Name", definition.DisplayName, 20f, TextColor,
                        TextAlignmentOptions.TopLeft, new Vector2(152, -16), new Vector2(310, 28));
                    CreateText(row, "Description", definition.Description, 16f, MutedColor,
                        TextAlignmentOptions.TopLeft, new Vector2(152, -48), new Vector2(308, 62), true);
                    CreateText(row, "Price", Format.Money(definition.Price), 20f, AccentColor,
                        TextAlignmentOptions.TopRight, new Vector2(470, -16), new Vector2(164, 28));

                    MachineDefinition captured = definition;
                    Button buy = CreateButton(
                        row,
                        "Buy",
                        "Купить",
                        new Vector2(474f, -53f),
                        new Vector2(164f, 44f),
                        () => BuyMachine(captured));

                    _shopRows.Add(new ShopRow
                    {
                        Definition = definition,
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
                new Vector2(0f, -606f),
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

        private void FillReel()
        {
            // Decorative cards are independent of the actual prize roll.
            var rng = new System.Random();
            for (int i=0; i<_reel.Length; i++)
            {
                int n = rng.Next(100);
                _reel[i] = n < 60 ? 0 : n < 90 ? 1 : n < 99 ? 2 : 3;
            }
        }

        private void Spin()
        {
            if (_drawEnd > 0f) return;
            ShopSystem shop = Game.Context.Shop;
            if (shop.Pending)
            {
                shop.Claim();
                RefreshShop();
                return;
            }
            if (!shop.Draw()) return;
            FillReel();
            _lastTick = -1;
            _flip = shop.Pending;
            _drawEnd = Time.unscaledTime + SpinSeconds + (_flip ? FlipSeconds : 0f);
            RefreshShop();
        }

        private void RefreshDraw(GameContext context)
        {
            var shop = context.Shop;
            float remaining = Mathf.Max(0, _drawEnd - Time.unscaledTime);
            bool spinning = remaining > 0;
            if (!spinning && _drawEnd > 0)
            {
                _drawEnd = 0;
                _revealEnd = Time.unscaledTime + .85f;
                if (shop.Pending || shop.LastPrize >= 3000) context.Audio?.PlaySale();
                else context.Audio?.PlayConfirm();
            }
            bool collected = shop.HasCar && shop.HasTractorPrize;
            const string mystery = "Техника";
            _drawOdds.text = "60% — 300 руб.     30% — 1 000 руб.     9% — 3 000 руб.     1% — "
                + (collected ? "15 000 руб." : mystery);
            _drawLabel.text = spinning ? "Открываем…" : shop.Pending
                ? (shop.ClearHangars > 0 ? "Забрать в ангар" : "Освободите ангар") : "Крутить · " + Format.Money(ShopSystem.DrawPrice);
            _drawButton.interactable = !spinning && (shop.Pending ? shop.ClearHangars > 0
                : context.Wallet.CanAfford(ShopSystem.DrawPrice));
            int win = !string.IsNullOrEmpty(shop.LastVehicle) ? 4
                : shop.LastPrize >= 15000 ? 3 : shop.LastPrize >= 3000 ? 2 : shop.LastPrize >= 1000 ? 1 : 0;
            _reel[StopIndex] = shop.DrawCount == 0 ? 3 : win;
            float rollTime = Mathf.Clamp(remaining - (_flip ? FlipSeconds : 0f), 0, SpinSeconds);
            float position = StopIndex - (StopIndex - 4) * Mathf.Pow(rollTime / SpinSeconds, 2.45f);
            float flip = _flip ? Mathf.Clamp01(1f - remaining / FlipSeconds) : 1f;
            float burst = Mathf.Clamp01((_revealEnd - Time.unscaledTime) / .85f);
            if (burst <= 0) _revealEnd = 0;
            for (int i = 0; i < _sparks.Length; i++)
            {
                var spark = _sparks[i];
                spark.enabled = burst > 0 && (win >= 2 || i % 3 == 0);
                if (!spark.enabled) continue;
                float angle = i * Mathf.PI * 2f / _sparks.Length;
                float radius = 1f - burst * burst;
                spark.rectTransform.anchoredPosition = new Vector2(
                    524 + Mathf.Cos(angle) * radius * (130 + i % 5 * 40),
                    -94 + Mathf.Sin(angle) * radius * (42 + i % 4 * 13));
                spark.rectTransform.localRotation = Quaternion.Euler(0,0,i * 15 + burst * 200);
                Color tint = i % 2 == 0 ? PrizeColors[win] : Color.white;
                tint.a = burst;
                spark.color = tint;
            }
            int focus = Mathf.RoundToInt(position);
            if (spinning && focus != _lastTick)
            {
                context.Audio?.PlayClick();
                _lastTick = focus;
            }
            for (int i=0; i<_cards.Length; i++)
            {
                int index = focus + i - 4;
                int kind = _reel[index];
                bool mysteryCard = kind == 3 && !collected && (index != StopIndex || shop.DrawCount == 0);
                float offset = index - position;
                float glow = Mathf.Clamp01(1f - Mathf.Abs(offset));
                var card = _cards[i];
                card.rectTransform.anchoredPosition = new Vector2(508 + 170 * offset,-51);
                card.rectTransform.localScale = Vector3.one * (.92f + .17f * glow);
                card.color = Color.Lerp(new Color(.07f,.09f,.14f),PrizeColors[kind],.19f + .68f * glow);
                if (index == StopIndex && flip < 1f)
                {
                    float scale = Mathf.Abs(Mathf.Cos(flip * Mathf.PI));
                    card.rectTransform.localScale = Vector3.Scale(card.rectTransform.localScale,
                        new Vector3(scale, 1f + .14f * (1f - scale), 1f));
                    if (flip < .5f)
                    {
                        card.color = Color.Lerp(PrizeColors[3], Color.white, flip);
                        _values[i].color = Color.black;
                        _values[i].text = "<b>Техника</b>";
                        continue;
                    }
                }
                if (index == StopIndex && burst > 0)
                    card.color = Color.Lerp(card.color,Color.white,burst * burst * .75f);
                _values[i].color = glow > .65f ? Color.black : Color.white;
                _values[i].text = kind == 4 || mysteryCard ? "<b>Техника</b>"
                    : "<size=13>РУБЛИ</size>\n<b>" + PrizeNames[kind] + "</b>";
            }
            _drawResult.color = spinning || shop.DrawCount == 0 ? Color.white : PrizeColors[win];
            _drawResult.text = spinning && rollTime <= 0f ? mystery
                : spinning ? "Крутка №" + shop.DrawCount
                : shop.DrawCount == 0 ? (collected ? "15 000 руб." : mystery)
                : win == 4 ? mystery : "Крутка №" + shop.DrawCount + "\n" + PrizeNames[win];
        }

        private void RefreshShop()
        {
            GameContext context = Game.Context;
            if (context == null || context.Shop == null)
            {
                return;
            }

            _balance.text = Format.Money(context.Wallet.Money);
            RefreshDraw(context);
            int clearHangars = context.Shop.ClearHangars;
            for (int i = 0; i < _shopRows.Count; i++)
            {
                ShopRow row = _shopRows[i];
                if (row.Definition == null)
                {
                    continue;
                }

                bool affordable = context.Shop.CanAfford(row.Definition);
                bool hasRoom = clearHangars > 0;
                bool owned = context.Shop.OwnedCount(row.Definition.Id) > 0;
                row.Buy.interactable = !owned && affordable && hasRoom;
                row.Buy.GetComponent<Image>().color = row.Buy.interactable ? UITheme.Green : UITheme.GreenDark;
                if (row.BuyLabel != null)
                {
                    row.BuyLabel.text = owned ? "Уже есть" : !affordable
                        ? "Нет денег"
                        : hasRoom
                            ? "Купить"
                            : "Нет места";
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
                                  + context.Vehicles.Implements.Count
                                  + "   Свободные ангары: "
                                  + clearHangars
                                  + "/"
                                  + context.Shop.HangarCount;
            }
        }

        private void BuildServicePage()
        {
            _servicePage = CreatePage("Service Page", GamePanel.Service);

            CreateText(
                _servicePage,
                "Note",
                "Дизель 6 руб./л · ремонт 20 руб. за 1% износа. Заправка считает только недостающие литры, техника должна стоять в жёлтой зоне СТО.",
                14f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(0f, 0f),
                new Vector2(1320f, 24f));
            CreateText(
                _servicePage,
                "Header Name",
                "ТЕХНИКА НА ПЛОЩАДКЕ",
                14f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(16f, -30f),
                new Vector2(500f, 20f));

            for (int i = 0; i < 6; i++)
            {
                var row = new ServiceRow();
                RectTransform rowRect = CreatePanel(
                    _servicePage,
                    "Service Row " + i,
                    new Vector2(0f, 1f),
                    new Vector2(0f, 1f),
                    new Vector2(0f, 1f),
                    new Vector2(0f, -54f - i * 88f),
                    new Vector2(1320f, 84f),
                    i % 2 == 0 ? RowColor : RowAltColor);
                row.Root = rowRect;

                row.Name = CreateText(
                    rowRect,
                    "Name",
                    string.Empty,
                    18f,
                    TextColor,
                    TextAlignmentOptions.TopLeft,
                    new Vector2(16f, -8f),
                    new Vector2(620f, 24f));
                row.Details = CreateText(
                    rowRect,
                    "Details",
                    string.Empty,
                    14f,
                    MutedColor,
                    TextAlignmentOptions.TopLeft,
                    new Vector2(16f, -34f),
                    new Vector2(620f, 24f));

                ServiceRow captured = row;
                row.Refuel = CreateButton(
                    rowRect,
                    "Refuel",
                    "Заправить",
                    new Vector2(660f, -19f),
                    new Vector2(195f, 46f),
                    () => RefuelServiceRow(captured),
                    FarmIcon.Fuel);
                row.RefuelLabel = row.Refuel.GetComponentInChildren<TextMeshProUGUI>();
                row.Repair = CreateButton(
                    rowRect,
                    "Repair",
                    "Починить",
                    new Vector2(870f, -19f),
                    new Vector2(195f, 46f),
                    () => RepairServiceRow(captured),
                    FarmIcon.Wrench);
                row.RepairLabel = row.Repair.GetComponentInChildren<TextMeshProUGUI>();
                row.Full = CreateButton(
                    rowRect,
                    "Full Service",
                    "Обслужить",
                    new Vector2(1080f, -19f),
                    new Vector2(195f, 46f),
                    () => FullServiceRow(captured),
                    FarmIcon.Gear);
                row.FullLabel = row.Full.GetComponentInChildren<TextMeshProUGUI>();

                rowRect.gameObject.SetActive(false);
                _serviceRows.Add(row);
            }

            _serviceEmpty = CreateText(
                _servicePage,
                "Empty",
                "На площадке нет техники.\nЗагоните трактор или комбайн в жёлтую зону СТО и нажмите X.",
                23f,
                MutedColor,
                TextAlignmentOptions.Center,
                new Vector2(0f, -220f),
                new Vector2(1320f, 120f),
                true);

            _serviceStatus = CreateText(
                _servicePage,
                "Status",
                string.Empty,
                14f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(0f, -592f),
                new Vector2(1320f, 24f));
        }

        private void RefuelServiceRow(ServiceRow row)
        {
            GameContext context = Game.Context;
            if (context == null || context.Vehicles == null || row == null || row.Vehicle == null)
            {
                return;
            }

            context.Vehicles.RefuelAtStation(row.Vehicle);
            RefreshService();
        }

        private void RepairServiceRow(ServiceRow row)
        {
            GameContext context = Game.Context;
            if (context == null || context.Vehicles == null || row == null || row.Vehicle == null)
            {
                return;
            }

            context.Vehicles.RepairAtStation(row.Vehicle);
            RefreshService();
        }

        private void FullServiceRow(ServiceRow row)
        {
            GameContext context = Game.Context;
            if (context == null || context.Vehicles == null || row == null || row.Vehicle == null)
            {
                return;
            }

            context.Vehicles.ServiceAtStation(row.Vehicle);
            RefreshService();
        }

        private void RefreshService()
        {
            GameContext context = Game.Context;
            if (context == null || _servicePage == null)
            {
                return;
            }

            ServiceStation station = context.ServiceStation;
            if (station == null || context.Vehicles == null)
            {
                HideServiceRows(0);
                if (_serviceEmpty != null)
                {
                    _serviceEmpty.gameObject.SetActive(true);
                }

                if (_serviceStatus != null)
                {
                    _serviceStatus.text = "СТО недоступно.";
                }

                return;
            }

            IReadOnlyList<VehicleController> nearby = station.NearbyVehicles;
            int count = nearby != null ? nearby.Count : 0;
            int shown = Mathf.Min(count, _serviceRows.Count);

            if (_serviceEmpty != null)
            {
                _serviceEmpty.gameObject.SetActive(count == 0);
            }

            for (int i = 0; i < _serviceRows.Count; i++)
            {
                ServiceRow row = _serviceRows[i];
                if (i >= shown)
                {
                    row.Vehicle = null;
                    row.Root.gameObject.SetActive(false);
                    continue;
                }

                VehicleController vehicle = nearby[i];
                row.Vehicle = vehicle;
                row.Root.gameObject.SetActive(true);
                row.Name.text = (i + 1) + ". " + vehicle.DisplayName;
                row.Details.text = "Топливо "
                                    + Format.Liters(vehicle.FuelL)
                                    + " / "
                                    + Format.Liters(vehicle.FuelCapacityL)
                                    + "   ·   износ "
                                    + vehicle.WearText;

                int refuelCost = context.Vehicles.GetRefuelCost(vehicle);
                int repairCost = context.Vehicles.GetRepairCost(vehicle);
                int totalCost = context.Vehicles.GetServiceCost(vehicle);
                bool canAffordFuel = context.Wallet == null || context.Wallet.CanAfford(refuelCost);
                bool canAffordRepair = context.Wallet == null || context.Wallet.CanAfford(repairCost);
                bool canAffordTotal = context.Wallet == null || context.Wallet.CanAfford(totalCost);

                row.Refuel.interactable = refuelCost > 0 && canAffordFuel;
                row.RefuelLabel.text = refuelCost > 0
                    ? "Заправить · " + Format.Number(refuelCost)
                    : "Бак полный";
                row.Repair.interactable = repairCost > 0 && canAffordRepair;
                row.RepairLabel.text = repairCost > 0
                    ? "Починить · " + Format.Number(repairCost)
                    : "Ремонт не нужен";
                row.Full.interactable = vehicle.NeedsService && canAffordTotal;
                row.FullLabel.text = vehicle.NeedsService
                    ? "Обслужить · " + Format.Number(totalCost)
                    : "Всё в порядке";
            }

            if (_serviceStatus != null)
            {
                string money = context.Wallet != null
                    ? "   ·   баланс: " + Format.Money(context.Wallet.Money)
                    : string.Empty;
                string extra = count > shown
                    ? "   ·   ещё " + (count - shown) + " не поместилось"
                    : string.Empty;
                _serviceStatus.text = "На площадке: " + count + " ед. техники" + money + extra;
            }
        }

        private void HideServiceRows(int from)
        {
            for (int i = from; i < _serviceRows.Count; i++)
            {
                _serviceRows[i].Vehicle = null;
                if (_serviceRows[i].Root != null)
                {
                    _serviceRows[i].Root.gameObject.SetActive(false);
                }
            }
        }

        private void BuildMarketPage()
        {
            _marketPage = CreatePage("Market Page", GamePanel.Market);

            CreateText(
                _marketPage,
                "Note",
                "Цены за 1 000 л меняются каждый день. После крупной продажи покупатель снизит цену до завтра.",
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
                new Vector2(238f, -34f),
                new Vector2(100f, 20f));
            CreateText(
                _marketPage,
                "Header Farm",
                "ФЕРМА",
                14f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(350f, -34f),
                new Vector2(120f, 20f));
            CreateText(
                _marketPage,
                "Header Elevator",
                "ЭЛЕВАТОР",
                14f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(488f, -34f),
                new Vector2(130f, 20f));
            CreateText(
                _marketPage,
                "Header Mill",
                "МЕЛЬНИЦА",
                14f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(632f, -34f),
                new Vector2(120f, 20f));
            CreateText(
                _marketPage,
                "Header Trend",
                "ТРЕНД",
                14f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(770f, -34f),
                new Vector2(80f, 20f));
            CreateText(
                _marketPage,
                "Header History",
                "ИСТОРИЯ",
                14f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(850f, -34f),
                new Vector2(320f, 20f));
            CreateText(
                _marketPage,
                "Header Forecast",
                "ПРОГНОЗ",
                14f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(1188f, -34f),
                new Vector2(150f, 20f));

            CropDatabase crops = CropDatabase.Load();
            int marketCropCount = CountCrops(crops);
            _marketScroll = CreateScrollList(
                _marketPage,
                "Market Scroll",
                new Vector2(0f, -60f),
                new Vector2(ContentWidth, 460f),
                6f + marketCropCount * 92f + 10f,
                out RectTransform marketRows);

            if (crops != null && crops.Crops != null)
            {
                for (int i = 0; i < crops.Crops.Length; i++)
                {
                    CropDefinition crop = crops.Crops[i];
                    if (crop == null)
                    {
                        continue;
                    }

                    int rowIndex = _marketRows.Count;
                    RectTransform row = CreatePanel(
                        marketRows,
                        "Market Row " + crop.Id,
                        new Vector2(0f, 1f),
                        new Vector2(0f, 1f),
                        new Vector2(0f, 1f),
                        new Vector2(0f, -6f - rowIndex * 92f),
                        new Vector2(1320f, 82f),
                        rowIndex % 2 == 0 ? RowColor : RowAltColor);

                    CreateText(
                        row,
                        "Name",
                        crop.DisplayName,
                        19f,
                        TextColor,
                        TextAlignmentOptions.TopLeft,
                        new Vector2(46f, -10f),
                        new Vector2(190f, 26f));
                    CreateText(
                        row,
                        "Yield",
                        Format.Number(Mathf.RoundToInt(crop.YieldLPerHa)) + " л/га",
                        13f,
                        MutedColor,
                        TextAlignmentOptions.TopLeft,
                        new Vector2(46f, -42f),
                        new Vector2(190f, 20f));

                    CreateIcon(
                        row,
                        "Crop Icon",
                        CropIcon(crop.Id),
                        new Vector2(5f, -22f),
                        38f,
                        new Vector2(0f, 1f));

                    TextMeshProUGUI basePrice = CreateText(
                        row,
                        "Base",
                        Format.Number(Mathf.RoundToInt(crop.PricePer1000L)),
                        17f,
                        MutedColor,
                        TextAlignmentOptions.TopLeft,
                        new Vector2(238f, -20f),
                        new Vector2(100f, 26f));
                    TextMeshProUGUI farmPrice = CreateText(
                        row,
                        "Farm",
                        "—",
                        17f,
                        TextColor,
                        TextAlignmentOptions.TopLeft,
                        new Vector2(350f, -13f),
                        new Vector2(120f, 54f));
                    TextMeshProUGUI elevatorPrice = CreateText(
                        row,
                        "Elevator",
                        "—",
                        17f,
                        TextColor,
                        TextAlignmentOptions.TopLeft,
                        new Vector2(488f, -13f),
                        new Vector2(130f, 54f));
                    TextMeshProUGUI millPrice = CreateText(
                        row,
                        "Mill",
                        "—",
                        17f,
                        TextColor,
                        TextAlignmentOptions.TopLeft,
                        new Vector2(632f, -13f),
                        new Vector2(120f, 54f));
                    TextMeshProUGUI trend = CreateText(
                        row,
                        "Trend",
                        "→",
                        22f,
                        MutedColor,
                        TextAlignmentOptions.TopLeft,
                        new Vector2(770f, -18f),
                        new Vector2(80f, 28f));
                    Image trendIcon = CreateIcon(
                        row,
                        "Trend Icon",
                        FarmIcon.ArrowUp,
                        new Vector2(772f, -17f),
                        22f,
                        new Vector2(0f, 1f));
                    trendIcon.gameObject.SetActive(false);
                    TextMeshProUGUI history = CreateText(
                        row,
                        "History",
                        "—",
                        15f,
                        MutedColor,
                        TextAlignmentOptions.TopLeft,
                        new Vector2(850f, -22f),
                        new Vector2(320f, 26f));
                    TextMeshProUGUI forecast = CreateText(
                        row,
                        "Forecast",
                        "—",
                        16f,
                        TextColor,
                        TextAlignmentOptions.TopLeft,
                        new Vector2(1188f, -20f),
                        new Vector2(150f, 26f));

                    _marketRows.Add(new MarketRow
                    {
                        Crop = crop,
                        BasePrice = basePrice,
                        FarmPrice = farmPrice,
                        ElevatorPrice = elevatorPrice,
                        MillPrice = millPrice,
                        Trend = trend,
                        TrendIcon = trendIcon,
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
                new Vector2(0f, -550f),
                new Vector2(1320f, 24f));

            _marketPoints = CreateText(
                _marketPage,
                "Points",
                string.Empty,
                14f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(0f, -576f),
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

                SellPoint farm = context.GetSalesPoint("farm");
                SellPoint elevator = context.GetSalesPoint("elevator");
                SellPoint mill = context.GetSalesPoint("mill");
                float farmPrice = farm != null ? farm.GetPricePer1000L(row.Crop.Id) : price;
                float elevatorPrice = elevator != null ? elevator.GetPricePer1000L(row.Crop.Id) : price;
                float millPrice = mill != null ? mill.GetPricePer1000L(row.Crop.Id) : price;
                bool farmBest = farmPrice >= elevatorPrice - 0.01f
                                && farmPrice >= millPrice - 0.01f;
                bool elevatorBest = elevatorPrice >= farmPrice - 0.01f
                                    && elevatorPrice >= millPrice - 0.01f;
                bool millBest = millPrice >= farmPrice - 0.01f
                                && millPrice >= elevatorPrice - 0.01f;

                row.BasePrice.text = Format.Number(Mathf.RoundToInt(row.Crop.PricePer1000L));
                SetPointPrice(
                    row.FarmPrice,
                    farmPrice,
                    farm != null ? Mathf.RoundToInt(
                        farm.PriceMultiplier * farm.GetVolumeFactor(row.Crop.Id) * 100f) : 0,
                    farmBest);
                SetPointPrice(
                    row.ElevatorPrice,
                    elevatorPrice,
                    elevator != null ? Mathf.RoundToInt(
                        elevator.PriceMultiplier
                        * elevator.GetVolumeFactor(row.Crop.Id) * 100f) : 0,
                    elevatorBest);
                SetPointPrice(
                    row.MillPrice,
                    millPrice,
                    mill != null ? Mathf.RoundToInt(
                        mill.PriceMultiplier * mill.GetVolumeFactor(row.Crop.Id) * 100f) : 0,
                    millBest);

                bool rising = trend > 0.005f;
                bool falling = trend < -0.005f;
                if (row.TrendIcon != null)
                {
                    row.TrendIcon.gameObject.SetActive(rising || falling);
                    if (rising || falling)
                    {
                        row.TrendIcon.sprite = FarmIcons.Get(
                            rising ? FarmIcon.ArrowUp : FarmIcon.ArrowDown);
                    }
                }

                row.Trend.gameObject.SetActive(!rising && !falling);
                row.Trend.text = "→";
                row.Trend.color = MutedColor;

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

            if (_marketSummary != null)
            {
                string online = context.Online != null
                    ? " · Онлайн: " + context.Online.StatusText
                    : string.Empty;
                float soldToday = 0f;
                if (context.SellPoints != null)
                {
                    for (int i = 0; i < context.SellPoints.Count; i++)
                    {
                        if (context.SellPoints[i] != null)
                        {
                            soldToday += context.SellPoints[i].TotalSoldToday;
                        }
                    }
                }

                _marketSummary.text = "Груз игрока: "
                                      + Format.Liters(context.Cargo != null
                                          ? context.Cargo.TotalLiters
                                          : 0f)
                                      + " · продано сегодня: " + Format.Liters(soldToday)
                                      + online;
            }

            if (_marketPoints != null)
            {
                var builder = new StringBuilder("Точки (пшеница): ");
                if (context.SellPoints != null)
                {
                    for (int i = 0; i < context.SellPoints.Count; i++)
                    {
                        SellPoint point = context.SellPoints[i];
                        if (point == null)
                        {
                            continue;
                        }

                        if (i > 0)
                        {
                            builder.Append(" · ");
                        }

                        builder.Append(point.DisplayName);
                        builder.Append(' ');
                        builder.Append(Format.Number(Mathf.RoundToInt(
                            point.GetPricePer1000L("wheat"))));
                    }
                }

                _marketPoints.text = builder.ToString();
            }
        }

        private static void SetPointPrice(
            TextMeshProUGUI text,
            float pricePer1000,
            int multiplierPercent,
            bool best)
        {
            if (text == null)
            {
                return;
            }

            text.text = Format.Number(Mathf.RoundToInt(pricePer1000))
                        + "\n<size=11>×" + multiplierPercent + "%</size>";
            text.color = best ? GoodColor : TextColor;
        }

        private void BuildWarehousePage()
        {
            _warehousePage = CreatePage("Warehouse Page", GamePanel.Warehouse);

            _warehouseSummary = CreateText(
                _warehousePage,
                "Summary",
                string.Empty,
                15f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(0f, 0f),
                new Vector2(900f, 44f));

            _warehouseDepositAll = CreateButton(
                _warehousePage,
                "Deposit All",
                "Сдать всё",
                new Vector2(966f, -8f),
                new Vector2(178f, 38f),
                DepositAllToStorage,
                FarmIcon.Silo);
            _warehouseFillCargo = CreateButton(
                _warehousePage,
                "Fill Cargo",
                "Забрать всё",
                new Vector2(1154f, -8f),
                new Vector2(178f, 38f),
                FillCargoFromStorage,
                FarmIcon.Trailer);

            CreateText(
                _warehousePage,
                "Header Name",
                "КУЛЬТУРА",
                14f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(16f, -48f),
                new Vector2(250f, 20f));
            CreateText(
                _warehousePage,
                "Header Stored",
                "НА СКЛАДЕ",
                14f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(300f, -48f),
                new Vector2(190f, 20f));
            CreateText(
                _warehousePage,
                "Header Cargo",
                "В ПРИЦЕПЕ / ГРУЗЕ",
                14f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(510f, -48f),
                new Vector2(250f, 20f));
            CreateText(
                _warehousePage,
                "Header Actions",
                "ПЕРЕГРУЗКА",
                14f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(800f, -48f),
                new Vector2(250f, 20f));

            CropDatabase crops = CropDatabase.Load();
            int warehouseCropCount = CountCrops(crops);
            _warehouseScroll = CreateScrollList(
                _warehousePage,
                "Warehouse Scroll",
                new Vector2(0f, -70f),
                new Vector2(ContentWidth, 516f),
                4f + warehouseCropCount * 86f + 10f,
                out RectTransform warehouseRows);

            if (crops != null && crops.Crops != null)
            {
                for (int i = 0; i < crops.Crops.Length; i++)
                {
                    CropDefinition crop = crops.Crops[i];
                    if (crop == null)
                    {
                        continue;
                    }

                    int rowIndex = _warehouseRows.Count;
                    RectTransform row = CreatePanel(
                        warehouseRows,
                        "Warehouse Row " + crop.Id,
                        new Vector2(0f, 1f),
                        new Vector2(0f, 1f),
                        new Vector2(0f, 1f),
                        new Vector2(0f, -4f - rowIndex * 86f),
                        new Vector2(1320f, 78f),
                        rowIndex % 2 == 0 ? RowColor : RowAltColor);

                    CreateIcon(
                        row,
                        "Crop Icon",
                        CropIcon(crop.Id),
                        new Vector2(16f, -12f),
                        24f,
                        new Vector2(0f, 1f));

                    CreateText(
                        row,
                        "Name",
                        crop.DisplayName,
                        19f,
                        TextColor,
                        TextAlignmentOptions.TopLeft,
                        new Vector2(46f, -8f),
                        new Vector2(240f, 26f));
                    CreateText(
                        row,
                        "Yield",
                        Format.Number(Mathf.RoundToInt(crop.YieldLPerHa)) + " л/га",
                        12f,
                        MutedColor,
                        TextAlignmentOptions.TopLeft,
                        new Vector2(46f, -38f),
                        new Vector2(240f, 18f));

                    TextMeshProUGUI stored = CreateText(
                        row,
                        "Stored",
                        "0 л",
                        20f,
                        AccentColor,
                        TextAlignmentOptions.TopLeft,
                        new Vector2(300f, -14f),
                        new Vector2(190f, 28f));
                    TextMeshProUGUI cargo = CreateText(
                        row,
                        "Cargo",
                        "0 л",
                        18f,
                        TextColor,
                        TextAlignmentOptions.TopLeft,
                        new Vector2(510f, -14f),
                        new Vector2(250f, 28f));

                    var warehouseRow = new WarehouseRow
                    {
                        Crop = crop,
                        Stored = stored,
                        Cargo = cargo
                    };

                    warehouseRow.Deposit = CreateButton(
                        row,
                        "Deposit",
                        "Сдать",
                        new Vector2(800f, -20f),
                        new Vector2(130f, 38f),
                        () => DepositCrop(warehouseRow));
                    warehouseRow.Withdraw = CreateButton(
                        row,
                        "Withdraw",
                        "Выдать",
                        new Vector2(950f, -20f),
                        new Vector2(130f, 38f),
                        () => WithdrawCrop(warehouseRow));

                    _warehouseRows.Add(warehouseRow);
                }
            }

            _warehouseStatus = CreateText(
                _warehousePage,
                "Status",
                string.Empty,
                14f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(0f, -596f),
                new Vector2(1320f, 70f));
        }

        private void RefreshWarehouse()
        {
            GameContext context = Game.Context;
            if (context == null || context.Storage == null || _warehouseSummary == null)
            {
                return;
            }

            GrainStorage storage = context.Storage;
            StoragePoint point = context.StoragePoint;
            bool driving = context.Vehicles != null && context.Vehicles.IsDriving;
            bool near = point != null && point.PlayerInRange && !driving;

            string holdLabel = "нет груза";
            CargoHold hold = point != null ? point.GetTransferCargo(out holdLabel) : null;
            float cargoTotal = hold != null ? hold.TotalLiters : 0f;
            float nearby = point != null ? point.NearbyTrailerLiters() : cargoTotal;

            _warehouseSummary.text = "Силос: <b>" + Format.Liters(storage.TotalLiters)
                                     + " / " + Format.Liters(storage.CapacityL)
                                     + "</b> · свободно "
                                     + Format.Liters(storage.FreeLiters)
                                     + "\nЗерно: " + storage.Describe(context.Crops, 3)
                                     + " · рядом: " + holdLabel
                                     + " (" + Format.Liters(nearby) + ")";

            if (Time.unscaledTime > _warehouseMessageUntil)
            {
                _warehouseMessage = string.Empty;
            }

            string status;
            if (!near)
            {
                status = driving
                    ? "Остановитесь у силоса и выйдите из техники, чтобы перегружать зерно."
                    : "Подойдите к синему силосу у фермы и нажмите F. Клавиша I открывает склад из любого места, но перегрузка доступна только рядом.";
            }
            else
            {
                status = "Перегрузка у силоса: выберите культуру или используйте «Сдать всё» / «Забрать всё». Кнопка F у силоса тоже открывает эту страницу.";
            }

            if (!string.IsNullOrEmpty(_warehouseMessage))
            {
                status = _warehouseMessage + "\n" + status;
            }

            _warehouseStatus.text = status;

            bool canDeposit = near && storage.FreeLiters > 0.5f && nearby > 0.5f;
            bool canWithdraw = near
                               && storage.TotalLiters > 0.5f
                               && hold != null
                               && hold.FreeLiters > 0.5f;
            if (_warehouseDepositAll != null)
            {
                _warehouseDepositAll.interactable = canDeposit;
            }

            if (_warehouseFillCargo != null)
            {
                _warehouseFillCargo.interactable = canWithdraw;
            }

            for (int i = 0; i < _warehouseRows.Count; i++)
            {
                WarehouseRow row = _warehouseRows[i];
                if (row.Crop == null)
                {
                    continue;
                }

                float stored = storage.GetLiters(row.Crop.Id);
                float inCargo = hold != null ? hold.GetLiters(row.Crop.Id) : 0f;

                row.Stored.text = Format.Liters(stored);
                row.Stored.color = stored > 0.5f ? AccentColor : MutedColor;
                row.Cargo.text = Format.Liters(inCargo);
                row.Cargo.color = inCargo > 0.5f ? TextColor : MutedColor;

                if (row.Deposit != null)
                {
                    row.Deposit.interactable = near
                                               && inCargo > 0.5f
                                               && storage.FreeLiters > 0.5f;
                }

                if (row.Withdraw != null)
                {
                    row.Withdraw.interactable = near
                                                && stored > 0.5f
                                                && hold != null
                                                && hold.FreeLiters > 0.5f;
                }
            }
        }

        private void DepositAllToStorage()
        {
            GameContext context = Game.Context;
            StoragePoint point = context != null ? context.StoragePoint : null;
            if (context == null
                || context.Storage == null
                || point == null
                || !point.PlayerInRange
                || (context.Vehicles != null && context.Vehicles.IsDriving))
            {
                SetWarehouseMessage("Подойдите к силосу пешком, чтобы перегрузить зерно.");
                return;
            }

            float moved = point.DepositAllNearby(context.Storage);
            SetWarehouseMessage(moved > 0.5f
                ? "На склад принято: " + Format.Liters(moved) + "."
                : "Рядом нет зерна для приёма.");
            RefreshWarehouse();
        }

        private void DepositCrop(WarehouseRow row)
        {
            GameContext context = Game.Context;
            StoragePoint point = context != null ? context.StoragePoint : null;
            CargoHold hold = point != null ? point.GetTransferCargo(out _) : null;
            if (context == null
                || context.Storage == null
                || point == null
                || hold == null
                || !point.PlayerInRange
                || (context.Vehicles != null && context.Vehicles.IsDriving))
            {
                SetWarehouseMessage("Подойдите к силосу пешком, чтобы перегрузить зерно.");
                return;
            }

            float moved = context.Storage.DepositCrop(hold, row.Crop.Id);
            SetWarehouseMessage(moved > 0.5f
                ? row.Crop.DisplayName + ": на склад " + Format.Liters(moved) + "."
                : "В ближайшем грузе нет " + row.Crop.DisplayName.ToLowerInvariant() + ".");
            RefreshWarehouse();
        }

        private void WithdrawCrop(WarehouseRow row)
        {
            GameContext context = Game.Context;
            StoragePoint point = context != null ? context.StoragePoint : null;
            CargoHold hold = point != null ? point.GetTransferCargo(out _) : null;
            if (context == null
                || context.Storage == null
                || point == null
                || hold == null
                || !point.PlayerInRange
                || (context.Vehicles != null && context.Vehicles.IsDriving))
            {
                SetWarehouseMessage("Подойдите к силосу пешком, чтобы перегрузить зерно.");
                return;
            }

            float moved = context.Storage.WithdrawTo(row.Crop.Id, hold);
            SetWarehouseMessage(moved > 0.5f
                ? row.Crop.DisplayName + ": выдано " + Format.Liters(moved) + "."
                : "Нет места в ближайшем грузе или на складе пусто.");
            RefreshWarehouse();
        }

        private void FillCargoFromStorage()
        {
            GameContext context = Game.Context;
            StoragePoint point = context != null ? context.StoragePoint : null;
            CargoHold hold = point != null ? point.GetTransferCargo(out _) : null;
            if (context == null
                || context.Storage == null
                || point == null
                || hold == null
                || !point.PlayerInRange
                || (context.Vehicles != null && context.Vehicles.IsDriving))
            {
                SetWarehouseMessage("Подойдите к силосу пешком, чтобы перегрузить зерно.");
                return;
            }

            float moved = context.Storage.WithdrawFill(hold);
            SetWarehouseMessage(moved > 0.5f
                ? "Из силоса выдано: " + Format.Liters(moved) + "."
                : "Прицеп или груз уже полон, либо склад пуст.");
            RefreshWarehouse();
        }

        private void SetWarehouseMessage(string message)
        {
            _warehouseMessage = message;
            _warehouseMessageUntil = Time.unscaledTime + 6f;
            if (Game.Context != null && Game.Context.UI != null && Game.Context.UI.Hud != null)
            {
                Game.Context.UI.Hud.ShowToast(message);
            }
        }

        private void BuildFinancePage()
        {
            _financePage = CreatePage("Finance Page", GamePanel.Finance);

            _financeSummary = CreateText(
                _financePage,
                "Summary",
                string.Empty,
                15f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(0f, 0f),
                new Vector2(1320f, 24f));

            CreateText(
                _financePage,
                "Land Header",
                "ЗЕМЛЯ",
                14f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(16f, -30f),
                new Vector2(400f, 20f));

            for (int i = 0; i < 2; i++)
            {
                var row = new LandRow();
                RectTransform rowRect = CreatePanel(
                    _financePage,
                    "Land Row " + i,
                    new Vector2(0f, 1f),
                    new Vector2(0f, 1f),
                    new Vector2(0f, 1f),
                    new Vector2(0f, -52f - i * 58f),
                    new Vector2(1320f, 52f),
                    i % 2 == 0 ? RowColor : RowAltColor);
                row.Root = rowRect;

                row.Name = CreateText(
                    rowRect,
                    "Name",
                    string.Empty,
                    18f,
                    TextColor,
                    TextAlignmentOptions.TopLeft,
                    new Vector2(14f, -5f),
                    new Vector2(300f, 22f));
                row.Details = CreateText(
                    rowRect,
                    "Details",
                    string.Empty,
                    13f,
                    MutedColor,
                    TextAlignmentOptions.TopLeft,
                    new Vector2(14f, -29f),
                    new Vector2(560f, 18f));
                row.Status = CreateText(
                    rowRect,
                    "Status",
                    string.Empty,
                    15f,
                    TextColor,
                    TextAlignmentOptions.TopLeft,
                    new Vector2(700f, -16f),
                    new Vector2(320f, 22f));

                LandRow captured = row;
                row.Buy = CreateButton(
                    rowRect,
                    "Buy",
                    "Купить",
                    new Vector2(1040f, -6f),
                    new Vector2(260f, 40f),
                    () => BuyLand(captured));
                row.BuyLabel = row.Buy.GetComponentInChildren<TextMeshProUGUI>();
                _landRows.Add(row);
            }

            CreateText(
                _financePage,
                "Loan Header",
                "КРЕДИТ",
                14f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(16f, -172f),
                new Vector2(400f, 20f));

            _financeLoanDetails = CreateText(
                _financePage,
                "Loan Details",
                string.Empty,
                15f,
                TextColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(16f, -194f),
                new Vector2(1320f, 22f));

            _financeLoanStatus = CreateText(
                _financePage,
                "Loan Status",
                string.Empty,
                13f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(16f, -216f),
                new Vector2(1320f, 18f));

            _borrow10 = CreateButton(
                _financePage,
                "Borrow 10",
                "Взять 10 000",
                new Vector2(0f, -244f),
                new Vector2(180f, 36f),
                () => BorrowMoney(10000));
            _borrow25 = CreateButton(
                _financePage,
                "Borrow 25",
                "Взять 25 000",
                new Vector2(190f, -244f),
                new Vector2(180f, 36f),
                () => BorrowMoney(25000));
            _borrow50 = CreateButton(
                _financePage,
                "Borrow 50",
                "Взять 50 000",
                new Vector2(380f, -244f),
                new Vector2(180f, 36f),
                () => BorrowMoney(50000));
            _repay10 = CreateButton(
                _financePage,
                "Repay 10",
                "Погасить 10 000",
                new Vector2(620f, -244f),
                new Vector2(220f, 36f),
                () => RepayLoan(10000));
            _repayAll = CreateButton(
                _financePage,
                "Repay All",
                "Погасить всё",
                new Vector2(850f, -244f),
                new Vector2(220f, 36f),
                () => RepayLoan(int.MaxValue));
            _repayAllLabel = _repayAll.GetComponentInChildren<TextMeshProUGUI>();

            CreateText(
                _financePage,
                "Report Header",
                "ОТЧЁТ ЗА 7 ИГРОВЫХ ДНЕЙ",
                14f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(16f, -292f),
                new Vector2(500f, 20f));

            _financeDays = CreateText(
                _financePage,
                "Days",
                string.Empty,
                14f,
                TextColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(16f, -316f),
                new Vector2(610f, 250f),
                true);

            _financeBreakdown = CreateText(
                _financePage,
                "Breakdown",
                string.Empty,
                14f,
                TextColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(646f, -316f),
                new Vector2(674f, 250f),
                true);

            _financeStatus = CreateText(
                _financePage,
                "Status",
                string.Empty,
                13f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(16f, -580f),
                new Vector2(1320f, 30f),
                true);
        }

        private void BuyLand(LandRow row)
        {
            GameContext context = Game.Context;
            if (context == null || context.Land == null || row == null)
            {
                return;
            }

            if (context.Land.TryBuy(row.FieldId))
            {
                context.Audio?.PlayConfirm();
            }
            else
            {
                context.Audio?.PlayError();
            }

            RefreshFinance();
        }

        private void BorrowMoney(int amount)
        {
            GameContext context = Game.Context;
            if (context == null || context.Loan == null)
            {
                return;
            }

            context.Loan.Borrow(amount);
            RefreshFinance();
        }

        private void RepayLoan(int amount)
        {
            GameContext context = Game.Context;
            if (context == null || context.Loan == null)
            {
                return;
            }

            if (amount == int.MaxValue)
            {
                context.Loan.RepayAll();
            }
            else
            {
                context.Loan.Repay(amount);
            }

            RefreshFinance();
        }

        private void RefreshFinance()
        {
            GameContext context = Game.Context;
            if (context == null || _financePage == null)
            {
                return;
            }

            int money = context.Wallet != null ? context.Wallet.Money : 0;
            int debt = context.Loan != null ? context.Loan.Debt : 0;
            int landValue = context.Land != null ? context.Land.OwnedLandValue : 0;
            int netWorth = money - debt + landValue;

            if (_financeSummary != null)
            {
                _financeSummary.text = "Баланс: "
                                       + Format.Money(money)
                                       + "   ·   долг: "
                                       + Format.Money(debt)
                                       + "   ·   земля: "
                                       + Format.Money(landValue)
                                       + "   ·   чистый капитал: "
                                       + Format.Money(netWorth);
            }

            IReadOnlyList<LandPlot> plots = context.Land != null
                ? context.Land.Plots
                : null;
            int plotCount = plots != null ? plots.Count : 0;

            for (int i = 0; i < _landRows.Count; i++)
            {
                LandRow row = _landRows[i];
                if (i >= plotCount)
                {
                    row.FieldId = null;
                    row.Root.gameObject.SetActive(false);
                    continue;
                }

                LandPlot plot = plots[i];
                row.FieldId = plot.Id;
                row.Root.gameObject.SetActive(true);
                row.Name.text = plot.DisplayName;
                row.Details.text = Format.Hectares(plot.Field.Width * plot.Field.Depth)
                                   + " · "
                                   + Format.Number(plot.Field.CellsX * plot.Field.CellsZ)
                                   + " клеток";

                if (plot.IsOwned)
                {
                    row.Status.text = "<color=#7ED37E>В собственности</color>";
                    row.Buy.interactable = false;
                    row.BuyLabel.text = "Куплено";
                }
                else
                {
                    bool affordable = context.Land.CanAfford(plot);
                    row.Status.text = affordable
                        ? "Не куплено"
                        : "<color=#E8806A>Не хватает денег</color>";
                    row.Buy.interactable = affordable;
                    row.BuyLabel.text = "Купить · " + Format.Number(plot.Price);
                }
            }

            if (context.Loan != null)
            {
                _financeLoanDetails.text = "Долг: "
                                           + Format.Money(debt)
                                           + "   ·   лимит: "
                                           + Format.Money(context.Loan.Limit)
                                           + "   ·   доступно: "
                                           + Format.Money(context.Loan.AvailableToBorrow);

                _financeLoanStatus.text = "Ставка "
                                          + Format.Decimal(context.Loan.DailyInterestRate * 100f, 1)
                                          + "% в игровой день · начислено процентов за всё время: "
                                          + Format.Money(context.Loan.TotalInterestAccrued);

                _borrow10.interactable = context.Loan.CanBorrow(10000);
                _borrow25.interactable = context.Loan.CanBorrow(25000);
                _borrow50.interactable = context.Loan.CanBorrow(50000);

                bool canRepay = debt > 0 && money > 0;
                _repay10.interactable = canRepay;
                _repayAll.interactable = canRepay;
                _repayAllLabel.text = canRepay
                    ? "Погасить всё · " + Format.Number(Mathf.Min(debt, money))
                    : "Погасить всё";
            }

            if (context.Finance != null && context.Clock != null)
            {
                _financeDays.text = BuildFinanceDays(context);
                _financeBreakdown.text = BuildFinanceBreakdown(context);
            }

            if (_financeStatus != null)
            {
                int availablePlots = 0;
                for (int i = 0; i < plotCount; i++)
                {
                    if (plots[i] != null && !plots[i].IsOwned)
                    {
                        availablePlots++;
                    }
                }

                _financeStatus.text = "Участков в продаже: "
                                      + availablePlots
                                      + " · кредит начисляет проценты каждый игровой день."
                                      + " Все операции попадают в отчёт и сохраняются вместе с игрой.";
            }
        }

        private static string BuildFinanceDays(GameContext context)
        {
            var builder = new StringBuilder();
            builder.AppendLine("<b>ДЕНЬ · ДОХОД · РАСХОД · ИТОГ</b>");

            int year = context.Clock.Year;
            int month = context.Clock.Month;
            int day = context.Clock.Day;

            for (int i = 0; i < 7; i++)
            {
                FinanceDayTotal entry = context.Finance.GetDay(year, month, day);
                int income = entry != null ? entry.Income : 0;
                int expense = entry != null ? entry.Expense : 0;
                int net = income - expense;

                builder.Append(day.ToString("00"));
                builder.Append('.');
                builder.Append(month.ToString("00"));
                builder.Append("   +");
                builder.Append(Format.Number(income));
                builder.Append("   -");
                builder.Append(Format.Number(expense));
                builder.Append("   <color=");
                builder.Append(net >= 0 ? "#7ED37E" : "#E8806A");
                builder.Append('>');
                builder.Append(net >= 0 ? "+" : "-");
                builder.Append(Format.Number(Mathf.Abs(net)));
                builder.AppendLine("</color>");

                day--;
                if (day <= 0)
                {
                    day = context.Clock.DaysPerMonth;
                    month--;
                    if (month <= 0)
                    {
                        month = 12;
                        year--;
                    }
                }
            }

            return builder.ToString();
        }

        private static string BuildFinanceBreakdown(GameContext context)
        {
            var builder = new StringBuilder();
            builder.AppendLine("<b>ИТОГИ ЗА ВСЮ ИГРУ</b>");
            builder.Append("Доходы: +");
            builder.AppendLine(Format.Money(context.Finance.TotalIncome));
            builder.Append("Расходы: -");
            builder.AppendLine(Format.Money(context.Finance.TotalExpense));
            builder.Append("Прибыль: ");
            builder.Append(context.Finance.Net >= 0 ? "+" : "-");
            builder.AppendLine(Format.Money(Mathf.Abs(context.Finance.Net)));
            builder.AppendLine();
            builder.AppendLine("<b>ПО КАТЕГОРИЯМ</b>");

            bool any = false;
            for (int i = 0; i < FinanceCategory.Ordered.Length; i++)
            {
                string category = FinanceCategory.Ordered[i];
                FinanceCategoryTotal total = context.Finance.GetCategory(category);
                if (total == null || (total.Income <= 0 && total.Expense <= 0))
                {
                    continue;
                }

                any = true;
                builder.Append(category);
                builder.Append(" · ");
                if (total.Income > 0)
                {
                    builder.Append('+');
                    builder.Append(Format.Number(total.Income));
                }

                if (total.Income > 0 && total.Expense > 0)
                {
                    builder.Append(" / ");
                }

                if (total.Expense > 0)
                {
                    builder.Append('-');
                    builder.Append(Format.Number(total.Expense));
                }

                builder.AppendLine();
            }

            if (!any)
            {
                builder.AppendLine("Пока нет операций.");
            }

            return builder.ToString();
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
            context.Finance?.Income(FinanceCategory.TestGrant, amount);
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
                if (environment == null)
                {
                    _environmentStatus.text = "Погода: — · Сезон: " + clock.SeasonName;
                }
                else
                {
                    // The forecast is a schedule: a running event shows how
                    // long it still lasts, a calm day shows when the next one
                    // is due. Otherwise "why is it raining forever" is a
                    // reasonable question.
                    string suffix = string.Empty;
                    if (!environment.WeatherOverrideActive)
                    {
                        if (environment.WeatherHoursLeft > 0.01f)
                        {
                            suffix = " · ещё "
                                     + Format.Decimal(environment.WeatherHoursLeft, 0)
                                     + " ч";
                        }
                        else
                        {
                            int daysLeft = DaysToNextWeatherEvent(clock, environment);
                            suffix = daysLeft <= 0
                                ? " · событие сегодня"
                                : " · событие через " + daysLeft + " дн.";
                        }
                    }

                    _environmentStatus.text = "Погода: " + environment.WeatherName
                                              + (environment.WeatherOverrideActive ? " (вручную)" : " (авто)")
                                              + suffix
                                              + " · Сезон: " + clock.SeasonName;
                }
            }

            if (_calendarStatus != null)
            {
                _calendarStatus.text = _calendarNote;
            }
        }

        /// <summary>
        /// Days until the next scheduled weather event, 0 when one starts
        /// today. Mirrors the schedule inside EnvironmentSystem.
        /// </summary>
        private static int DaysToNextWeatherEvent(GameClock clock, EnvironmentSystem environment)
        {
            if (clock == null || environment == null)
            {
                return -1;
            }

            int daysPerMonth = Mathf.Max(1, clock.DaysPerMonth);
            for (int offset = 0; offset <= EnvironmentSystem.EventPeriodDays; offset++)
            {
                int day = clock.Day + offset;
                int month = clock.Month;
                int year = clock.Year;
                while (day > daysPerMonth)
                {
                    day -= daysPerMonth;
                    month++;
                    if (month > 12)
                    {
                        month = 1;
                        year++;
                    }
                }

                if (environment.TryGetScheduledEvent(year, month, day, out _, out _, out _))
                {
                    return offset;
                }
            }

            return -1;
        }

        private static string FormatMonths(int[] months)        {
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
            builder.AppendLine("F — сесть в технику / выйти / продать урожай / открыть магазин / открыть склад у силоса.");
            builder.AppendLine("I — склад и силос: хранение урожая, перегрузка в прицеп и обратно.");
            builder.AppendLine("Урожай можно продать на ферме, элеваторе или мельнице — цены и суточный спрос различаются.");
            builder.AppendLine("X — заправить и отремонтировать технику рядом. На СТО у фермы X открывает меню обслуживания.");
            builder.AppendLine("В жёлтой зоне СТО можно заправить или починить трактор и комбайн по отдельности либо всё сразу.");
            builder.AppendLine("1–4 — ручные инструменты, ЛКМ — работа по полю.");
            builder.AppendLine("Ручные инструменты берут только клетку под курсором и только вплотную к фермеру.");
            builder.AppendLine("T — +1 час, Y — +1 день, N — до созревания. Колесо — зум, средняя кнопка — панорама.");
            builder.AppendLine();
            builder.AppendLine("<b><color=#E0A050>ТЕХНИКА</color></b>");
            builder.AppendLine("W/S — газ и назад, A/D — руль, Space — опустить/поднять орудие или жатку.");
            builder.AppendLine("G — сцепить или отцепить орудие/прицеп (сзади только одно). Сцепить можно только");
            builder.AppendLine("подъехав задом вплотную: подсказка показывает, сколько метров осталось до замка.");
            builder.AppendLine("V — культура сеялки. Прицепы и орудия стоят на дворе — подъезжайте задом и жмите G.");
            builder.AppendLine("U — выгрузить бункер комбайна в прицеп (подъедьте к прицепу), P — продать урожай из прицепа.");
            builder.AppendLine("Фары на комбайне и тракторе включаются сами, когда темнеет, и гаснут на рассвете.");
            builder.AppendLine("Схема: намолотил бункер → U в прицеп → прицеп к зелёной точке → P или F; у баланса всплечёт «+N руб.».");
            builder.AppendLine();
            builder.AppendLine("<b><color=#E0A050>ЭКОНОМИКА И ИНТЕРФЕЙС</color></b>");
            builder.AppendLine("B — магазин техники, J — рынок, K — календарь, M — карта, L — рейтинг.");
            builder.AppendLine("В календаре также меняются время, погода и сезон; кнопка «Выдать 100 000 руб.» добавляет тестовые деньги.");
            builder.AppendLine("Рейтинг ферм показывает ботов, которые зарабатывают деньги, и баланс игрока; первое место по балансу — лучшее хозяйство.");
            builder.AppendLine("F1 — помощь, F3 — сохранения, F5 — быстрое сохранение, F9 — быстрая загрузка.");
            builder.AppendLine("F2 — счётчик FPS и отладочная статистика: по умолчанию скрыт, нажмите ещё раз, чтобы убрать.");
            builder.AppendLine("H — скрыть или вернуть часть интерфейса: верхняя панель и спидометр остаются на экране.");
            builder.AppendLine("F4 — полностью скрыть или вернуть весь интерфейс, включая верхнюю панель и спидометр.");
            builder.AppendLine("Esc — закрыть панель или открыть сохранения.");
            builder.AppendLine();
            builder.AppendLine("<b><color=#E0A050>СОВЕТЫ</color></b>");
            builder.AppendLine("Стартовый набор техники уже выдан. Магазин добавляет вторые тракторы, комбайны,");
            builder.AppendLine("прицепы и орудия — это удобно для больших полей и параллельной работы.");
            builder.AppendLine("Цены на зерно меняются каждый игровой день. Продавайте на пике и следите за прогнозом.");
            builder.AppendLine("Автосохранение пишется при смене дня и после крупных покупок; ручных слотов три.");
            return builder.ToString();
        }

        private const float IslandScale = 1.4f;
        private const float YardScale = 3.6f;
        private static readonly Vector2 YardCenter = new Vector2(24, -91);
        private RectTransform _yard;
        private Texture2D _islandTexture;

        private void BuildMapPage()
        {
            _mapPage = CreatePage("Map Page", GamePanel.Map);
            var top = new Vector2(0, 1);
            _mapArea = CreatePanel(_mapPage, "Island", top, top, top,
                Vector2.zero, new Vector2(640, 640), UITheme.GreenDark);
            CreateText(_mapPage, "Detail", "Ферма и ангары", 24, TextColor,
                TextAlignmentOptions.Left, new Vector2(668,0), new Vector2(480,36));
            _yard = CreatePanel(_mapPage, "Yard", top, top, top, new Vector2(668,-48),
                new Vector2(650,320), new Color32(59,94,77,255));
            _yard.gameObject.AddComponent<RectMask2D>();

            string[] labels = { "Вы", "Трактор", "Комбайн", "Прицеп", "Ламба V12" };
            for (int i = 0; i < labels.Length; i++)
            {
                var pos = new Vector2(669 + i * 130, -386);
                CreatePanel(_mapPage, labels[i], top, top, top, pos + new Vector2(0,-6),
                    new Vector2(16,16), MapColors[i]);
                CreateText(_mapPage, "Key", labels[i], 17, TextColor,
                    TextAlignmentOptions.Left, pos + new Vector2(23,0), new Vector2(107,28));
            }
            CreateText(_mapPage, "Fields", "Состояние полей", 23, TextColor,
                TextAlignmentOptions.Left, new Vector2(668,-428), new Vector2(480,36));
        }

        private static readonly Color[] MapColors = {
            Color.white, new Color32(255,111,85,255), new Color32(86,189,255,255),
            UITheme.GreenLight, new Color32(212,242,65,255)
        };

        // One projection for the coastline, fields, roads and moving markers.
        private void DrawIsland()
        {
            if (_islandTexture != null) return;
            const int size = 640;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x - 319.5f, y - 319.5f) / IslandScale;
                float d = p.magnitude - IslandShape.RadiusAtPoint(p.x, p.y);
                float noise = Mathf.PerlinNoise(x * .027f, y * .027f);
                Color c = d > 0
                    ? Color.Lerp(new Color32(50,149,154,255), new Color32(18,53,75,255), Mathf.Clamp01(d / 32))
                    : Color.Lerp(new Color32(52,101,77,255), new Color32(111,157,91,255), noise);
                if (Mathf.Abs(d) < 1.3f) c = new Color32(222,221,166,255);
                if (x % 70 == 40 || y % 70 == 40) c = Color.Lerp(c,Color.white,.07f);
                pixels[y * size + x] = c;
            }
            _islandTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            _islandTexture.SetPixels32(pixels);
            _islandTexture.Apply(false,true);
            var image = _mapArea.gameObject.GetComponent<Image>();
            image.enabled = false;
            var layer = new GameObject("Coast",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
            layer.transform.SetParent(_mapArea,false);
            layer.rectTransform.sizeDelta = new Vector2(size,size);
            layer.texture = _islandTexture;
            layer.raycastTarget = false;
            CreateText(_mapArea,"North","С",22,Color.white,TextAlignmentOptions.Center,
                new Vector2(568,-17),new Vector2(50,30));
            CreateIcon(_mapArea,"North arrow",FarmIcon.ArrowUp,new Vector2(580,-47),26,new Vector2(0,1));
            CreateText(_mapArea,"Scale","50 м",17,Color.white,TextAlignmentOptions.Center,
                new Vector2(20,-583),new Vector2(70,28));
            CreatePanel(_mapArea,"Scale",Vector2.up,Vector2.up,Vector2.up,new Vector2(20,-614),
                new Vector2(70,3),Color.white);
        }

        private void OnDestroy()
        {
            if (_islandTexture != null) RuntimeUtility.Destroy(_islandTexture);
        }

        private RectTransform MapBlock(RectTransform parent, Vector2 position, Vector2 size, Color tint, string label = "")
        {
            var mid = Vector2.one * .5f;
            var rect = CreatePanel(parent, "Map " + label, mid, mid, mid, position, size, tint);
            _mapMarkers.Add(rect.gameObject);
            if (label.Length > 0)
                CreateStretchText(rect, "Label", label, 17, Color.white, TextAlignmentOptions.Center);
            return rect;
        }

        private void RefreshMap()
        {
            var context = Game.Context;
            if (context == null || _mapArea == null) return;
            DrawIsland();
            foreach (var marker in _mapMarkers)
            {
                marker.SetActive(false);
                RuntimeUtility.Destroy(marker);
            }
            _mapMarkers.Clear();
            Vector2 XZ(Vector3 p) => new Vector2(p.x,p.z);
            Vector2 Yard(Vector3 p) => (XZ(p) - YardCenter) * YardScale;
            Color road = new Color32(193,162,112,255);
            MapBlock(_mapArea,new Vector2(0,25)*IslandScale,new Vector2(300,6)*IslandScale,road);
            MapBlock(_mapArea,new Vector2(0,-30)*IslandScale,new Vector2(6,110)*IslandScale,road);
            // The overview and close-up use the same positions and footprints.
            void Footprint(float x, float z, float w, float h, Color tint)
            {
                Vector2 p = new Vector2(x,z);
                Vector2 size = new Vector2(w,h);
                MapBlock(_mapArea,p*IslandScale,size*IslandScale,tint);
                MapBlock(_yard,(p-YardCenter)*YardScale,size*YardScale,tint);
            }
            Color paving = new Color32(123,135,125,255);
            Footprint(74,-92,70,62,paving);
            Footprint(0,-85,32,32,road);
            Footprint(0,-64,6,42,road);
            Footprint(29,-84,45,7,road);
            Footprint(76,-96,55,8,new Color32(182,177,143,255));
            Footprint(0,-108,6,26,road);
            Footprint(0,-120,84,5,road);
            // Split the fence at the road and at the shop gate.
            Color fence = new Color32(226,202,153,255);
            foreach (int side in new[] {-1,1})
            {
                Footprint(19*side,-58,26,1,fence);
                Footprint(18*side,-108,28,1,fence);
            }
            Footprint(-32,-83,1,50,fence);
            Footprint(32,-68,1,20,fence);
            Footprint(32,-99,1,18,fence);

            Color tile = new Color32(208,99,66,255);
            Color slate = new Color32(51,72,83,255);
            Footprint(-24,-78,12,16,tile);
            Footprint(-24,-78,2,16,new Color32(255,177,112,255));
            Footprint(24,-80,12,15,slate);
            Footprint(18,-90,9,9,UITheme.CreamSoft);
            Footprint(46,-68,12,10,tile);
            foreach (var bay in ShopArea.Bays)
            {
                Footprint(bay.Center.x,bay.Center.z,11,15,slate);
                Footprint(bay.Center.x,bay.Center.z+7,9,1.5f,UITheme.OrangeLight);
                MapBlock(_yard,Yard(bay.Center),new Vector2(30,30),UITheme.GreenDark,(bay.Index+1).ToString());
            }
            MapBlock(_mapArea,new Vector2(-15,-68)*IslandScale,new Vector2(81,27),UITheme.GreenDark,"Ферма");
            MapBlock(_mapArea,new Vector2(77,-64)*IslandScale,new Vector2(87,27),UITheme.GreenDark,"Ангары");
            MapBlock(_yard,Yard(new Vector3(76,0,-120)),new Vector2(94,24),slate,"Ангары");

            for (int i = 0; i < context.Fields.Fields.Count; i++)
            {
                var grid = context.Fields.Fields[i];
                int sown = grid.CountSoil(SoilState.Sown);
                int tilled = grid.CountSoil(SoilState.Plowed);
                int cut = grid.CellsX * grid.CellsZ - sown - tilled;
                bool planted = sown >= Mathf.Max(tilled,cut);
                Color color = planted ? new Color32(47,136,68,255) : tilled > cut
                    ? new Color32(126,79,53,255) : new Color32(185,133,54,255);
                string status = planted ? "Посевы" : tilled > cut ? "Вспахано" : "Стерня";
                var size = new Vector2(grid.Width,grid.Depth)*IslandScale;
                var field = MapBlock(_mapArea,XZ(grid.Center)*IslandScale,size,color);
                for (float x = 6; x < size.x-4; x+=8)
                    CreatePanel(field,"Row",Vector2.up,Vector2.up,Vector2.up,new Vector2(x,-5),
                        new Vector2(2,size.y-10),new Color(0,0,0,.12f));
                MapBlock(_mapArea,XZ(grid.Center)*IslandScale,new Vector2(30,28),UITheme.GreenDark,grid.Id);
                var card = MapBlock(_mapPage,new Vector2(152 + i%2*330, -189 - i/2*80),
                    new Vector2(318,68),RowColor);
                CreatePanel(card,"Swatch",Vector2.up,Vector2.up,Vector2.up,new Vector2(13,-12),
                    new Vector2(44,44),color);
                CreateText(card,"ID",grid.Id,21,Color.white,TextAlignmentOptions.Center,
                    new Vector2(13,-12),new Vector2(44,44));
                CreateText(card,"State",status,19,TextColor,TextAlignmentOptions.Left,
                    new Vector2(71,-10),new Vector2(146,48));
                CreateText(card,"Area",Format.Hectares(grid.Width*grid.Depth),16,MutedColor,TextAlignmentOptions.Right,
                    new Vector2(201,-10),new Vector2(102,48));
            }

            void Place(Transform t, string label, FarmIcon icon, Vector2 labelOffset)
            {
                Vector2 pos = Yard(t.position);
                // The overview only needs the outlying sale points. Closely
                // grouped services have their own labels in the yard close-up.
                if (t.position.z < -110)
                {
                    var pin = MapBlock(_mapArea,XZ(t.position)*IslandScale,Vector2.one*22,UITheme.GreenDark);
                    CreateIcon(pin,"Symbol",icon,Vector2.zero,19,Vector2.one*.5f);
                }
                var tag = MapBlock(_yard,pos+labelOffset,new Vector2(44+label.Length*9,31),UITheme.GreenDark);
                CreateIcon(tag,"Symbol",icon,new Vector2(5,-5),21,Vector2.up);
                CreateText(tag,"Label",label,16,TextColor,TextAlignmentOptions.Left,new Vector2(30,0),
                    new Vector2(tag.sizeDelta.x-30,31));
            }
            foreach (var point in context.SellPoints)
            {
                var shift = point.Id=="farm" ? new Vector2(-29,0) : point.Id=="mill" ? new Vector2(-22,0) : Vector2.zero;
                Place(point.transform,point.DisplayName,FarmIcon.Coin,shift);
            }
            Place(context.StoragePoint.transform,"Силос",FarmIcon.Silo,new Vector2(0,-20));
            Place(context.ShopPoint.transform,"Магазин",FarmIcon.Tractor,new Vector2(22,25));
            Place(context.ServiceStation.transform,"СТО",FarmIcon.Wrench,Vector2.zero);

            void Mark(Transform t, int kind)
            {
                float size = kind == 0 ? 16 : 12;
                foreach (var panel in new[] { _mapArea, _yard })
                {
                    Vector2 pos = panel == _mapArea ? XZ(t.position)*IslandScale : Yard(t.position);
                    if (!panel.rect.Contains(pos + panel.rect.center)) continue;
                    if (panel == _mapArea && _yard.rect.Contains(Yard(t.position) + _yard.rect.center) && kind != 0)
                        continue;
                    MapBlock(panel,pos,Vector2.one*(size+6),UITheme.GreenDark);
                    MapBlock(panel,pos,Vector2.one*size,MapColors[kind]);
                }
            }
            var fleet = context.Vehicles;
            if (fleet.Car != null) Mark(fleet.Car.transform,4);
            foreach (var tractor in fleet.Tractors) if (tractor != null) Mark(tractor.transform,1);
            foreach (var combine in fleet.Combines) if (combine != null) Mark(combine.transform,2);
            foreach (var trailer in fleet.Trailers) if (trailer != null) Mark(trailer.transform,3);
            Mark(fleet.ActiveVehicle != null ? fleet.ActiveVehicle.transform : context.Player.transform,0);
        }

        private void BuildSavesPage()
        {
            _savesPage = CreatePage("Saves Page", GamePanel.Saves);

            _savesHeader = CreateText(
                _savesPage,
                "Header",
                string.Empty,
                14f,
                TextColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(0f, -2f),
                new Vector2(980f, 24f));

            _autosaveToggle = CreateButton(
                _savesPage,
                "Autosave Toggle",
                "Авто: вкл",
                new Vector2(1000f, -2f),
                new Vector2(165f, 32f),
                ToggleAutoSave);
            _autosaveLabel = _autosaveToggle.GetComponentInChildren<TextMeshProUGUI>();
            _autosaveLabel.fontSize = 14f;

            _autosaveNow = CreateButton(
                _savesPage,
                "Autosave Now",
                "Автосейв",
                new Vector2(1175f, -2f),
                new Vector2(145f, 32f),
                SaveAutoNow);
            _autosaveNow.GetComponentInChildren<TextMeshProUGUI>().fontSize = 14f;

            _savesHint = CreateText(
                _savesPage,
                "Path",
                string.Empty,
                12f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(0f, -38f),
                new Vector2(1320f, 18f));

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
                    new Vector2(0f, -60f - i * 140f),
                    new Vector2(1320f, 128f),
                    i % 2 == 0 ? RowColor : RowAltColor);

                TextMeshProUGUI name = CreateText(
                    row,
                    "Name",
                    auto ? "Автосохранение" : "Слот " + slot,
                    19f,
                    AccentColor,
                    TextAlignmentOptions.TopLeft,
                    new Vector2(16f, -8f),
                    new Vector2(230f, 24f));

                TextMeshProUGUI version = CreateText(
                    row,
                    "Version",
                    string.Empty,
                    12f,
                    MutedColor,
                    TextAlignmentOptions.TopLeft,
                    new Vector2(250f, -11f),
                    new Vector2(230f, 18f));

                TextMeshProUGUI summary = CreateText(
                    row,
                    "Summary",
                    "пусто",
                    15f,
                    TextColor,
                    TextAlignmentOptions.TopLeft,
                    new Vector2(16f, -34f),
                    new Vector2(780f, 22f));

                TextMeshProUGUI details = CreateText(
                    row,
                    "Details",
                    string.Empty,
                    13f,
                    MutedColor,
                    TextAlignmentOptions.TopLeft,
                    new Vector2(16f, -56f),
                    new Vector2(780f, 20f));

                TextMeshProUGUI date = CreateText(
                    row,
                    "Date",
                    string.Empty,
                    12f,
                    MutedColor,
                    TextAlignmentOptions.TopLeft,
                    new Vector2(16f, -78f),
                    new Vector2(780f, 18f));

                Button quick = CreateButton(
                    row,
                    "Quick",
                    "Сделать быстрым",
                    new Vector2(16f, -100f),
                    new Vector2(165f, 22f),
                    () => SelectQuickSlot(slot));
                TextMeshProUGUI quickLabel = quick.GetComponentInChildren<TextMeshProUGUI>();
                quickLabel.fontSize = 13f;
                quick.gameObject.SetActive(!auto);

                Button save = CreateButton(
                    row,
                    "Save",
                    auto ? "Записать" : "Сохранить",
                    new Vector2(820f, -40f),
                    new Vector2(150f, 38f),
                    () => SaveSlot(slot));
                TextMeshProUGUI saveLabel = save.GetComponentInChildren<TextMeshProUGUI>();

                Button load = CreateButton(
                    row,
                    "Load",
                    "Загрузить",
                    new Vector2(982f, -40f),
                    new Vector2(150f, 38f),
                    () => LoadSlot(slot));
                TextMeshProUGUI loadLabel = load.GetComponentInChildren<TextMeshProUGUI>();

                Button delete = CreateButton(
                    row,
                    "Delete",
                    "Удалить",
                    new Vector2(1144f, -40f),
                    new Vector2(150f, 38f),
                    () => DeleteSlot(slot));
                TextMeshProUGUI deleteLabel = delete.GetComponentInChildren<TextMeshProUGUI>();

                if (auto)
                {
                    delete.interactable = false;
                }

                _saveRows.Add(new SaveRow
                {
                    Slot = slot,
                    Background = row.GetComponent<Image>(),
                    Name = name,
                    Version = version,
                    Summary = summary,
                    Details = details,
                    Date = date,
                    Save = save,
                    SaveLabel = saveLabel,
                    Load = load,
                    LoadLabel = loadLabel,
                    Delete = delete,
                    DeleteLabel = deleteLabel,
                    Quick = quick,
                    QuickLabel = quickLabel
                });
            }

            CreateText(
                _savesPage,
                "Hint",
                "F5 — сохранить в быстрый слот · F9 — загрузить · автосейв пишется при смене дня, выходе и по таймеру.",
                12f,
                MutedColor,
                TextAlignmentOptions.TopLeft,
                new Vector2(0f, -618f),
                new Vector2(1320f, 22f));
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

            SaveSlotInfo info = SaveSystem.GetInfo(slot);
            bool pending = _pendingSaveSlot == slot && Time.unscaledTime < _pendingSaveUntil;
            if (info.Exists && !pending)
            {
                _pendingSaveSlot = slot;
                _pendingSaveUntil = Time.unscaledTime + 4f;
                _pendingLoadSlot = -1;
                _pendingDeleteSlot = -1;
                RefreshSaves();
                return;
            }

            _pendingSaveSlot = -1;
            _pendingLoadSlot = -1;
            _pendingDeleteSlot = -1;
            if (slot == SaveSystem.AutoSlot)
            {
                context.SaveManager.SaveAutoNow();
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

            // Loading discards the current session, so the first click arms
            // the same four-second confirmation used by save and delete.
            SaveSlotInfo info = SaveSystem.GetInfo(slot);
            bool pending = _pendingLoadSlot == slot
                           && Time.unscaledTime < _pendingLoadUntil;
            if (info.Exists && !pending)
            {
                _pendingLoadSlot = slot;
                _pendingLoadUntil = Time.unscaledTime + 4f;
                _pendingSaveSlot = -1;
                _pendingDeleteSlot = -1;
                RefreshSaves();
                return;
            }

            _pendingSaveSlot = -1;
            _pendingLoadSlot = -1;
            _pendingDeleteSlot = -1;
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

            bool pending = _pendingDeleteSlot == slot && Time.unscaledTime < _pendingDeleteUntil;
            if (!pending)
            {
                _pendingDeleteSlot = slot;
                _pendingDeleteUntil = Time.unscaledTime + 4f;
                _pendingSaveSlot = -1;
                _pendingLoadSlot = -1;
                RefreshSaves();
                return;
            }

            _pendingDeleteSlot = -1;
            _pendingSaveSlot = -1;
            _pendingLoadSlot = -1;
            SaveSystem.Delete(slot);
            RefreshSaves();
        }

        private void SelectQuickSlot(int slot)
        {
            GameContext context = Game.Context;
            if (context == null || context.SaveManager == null)
            {
                return;
            }

            context.SaveManager.SelectSlot(slot);
            _pendingLoadSlot = -1;
            _pendingSaveSlot = -1;
            _pendingDeleteSlot = -1;
            RefreshSaves();
        }

        private void ToggleAutoSave()
        {
            GameContext context = Game.Context;
            if (context == null || context.SaveManager == null)
            {
                return;
            }

            context.SaveManager.SetAutoSaveEnabled(!context.SaveManager.AutoSaveEnabled);
            RefreshSaves();
        }

        private void SaveAutoNow()
        {
            GameContext context = Game.Context;
            if (context == null || context.SaveManager == null)
            {
                return;
            }

            _pendingSaveSlot = -1;
            _pendingLoadSlot = -1;
            _pendingDeleteSlot = -1;
            context.SaveManager.SaveAutoNow();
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
            GameContext context = Game.Context;
            SaveManager manager = context != null ? context.SaveManager : null;

            if (_savesHint != null)
            {
                _savesHint.text = "Выберите слот для быстрого сохранения по F5.";
            }

            if (_savesHeader != null)
            {
                _savesHeader.text = "Автосохранение   "
                                   + (manager != null ? manager.AutoSaveStatusText : "недоступен")
                                   + " · быстрый слот: "
                                   + (manager != null ? manager.SelectedSlot : SaveSystem.FirstManualSlot);
            }

            if (_autosaveLabel != null)
            {
                _autosaveLabel.text = manager != null && manager.AutoSaveEnabled
                    ? "Авто: вкл"
                    : "Авто: выкл";
            }

            if (_autosaveToggle != null)
            {
                Image image = _autosaveToggle.targetGraphic as Image;
                if (image != null)
                {
                    image.color = manager != null && manager.AutoSaveEnabled
                        ? UITheme.Green
                        : UITheme.PaperDeep;
                }
            }

            if (_pendingSaveSlot >= 0 && Time.unscaledTime >= _pendingSaveUntil)
            {
                _pendingSaveSlot = -1;
            }

            if (_pendingLoadSlot >= 0 && Time.unscaledTime >= _pendingLoadUntil)
            {
                _pendingLoadSlot = -1;
            }

            if (_pendingDeleteSlot >= 0 && Time.unscaledTime >= _pendingDeleteUntil)
            {
                _pendingDeleteSlot = -1;
            }

            for (int i = 0; i < _saveRows.Count; i++)
            {
                SaveRow row = _saveRows[i];
                SaveSlotInfo info = SaveSystem.GetInfo(row.Slot);
                bool quick = manager != null && row.Slot == manager.SelectedSlot;

                if (row.Background != null)
                {
                    row.Background.color = quick
                        ? UITheme.GreenDark
                        : (row.Slot % 2 == 0 ? RowColor : RowAltColor);
                }

                row.Version.text = info.IsLegacy ? "Старая версия" : string.Empty;
                row.Version.color = info.IsLegacy ? UITheme.OrangeLight : MutedColor;

                row.Summary.text = info.Exists ? info.Summary : "Свободный слот";
                row.Details.text = info.Exists
                    ? "Склад: " + Format.Liters(info.StorageLiters)
                      + " · продажи сегодня: " + Format.Liters(info.SalesLiters)
                      + " · долг: " + Format.Money(info.Debt)
                      + " · земель: " + info.OwnedFields
                    : string.Empty;
                row.Date.text = info.Exists && !string.IsNullOrEmpty(info.SavedAt)
                    ? info.SavedAt
                    : string.Empty;

                row.Load.gameObject.SetActive(info.Exists);
                row.Delete.gameObject.SetActive(info.Exists && row.Slot != SaveSystem.AutoSlot);

                bool savePending = _pendingSaveSlot == row.Slot
                                   && Time.unscaledTime < _pendingSaveUntil;
                row.SaveLabel.text = savePending
                    ? "Точно?"
                    : info.Exists
                        ? "Перезаписать"
                        : row.Slot == SaveSystem.AutoSlot ? "Записать" : "Сохранить";

                bool loadPending = _pendingLoadSlot == row.Slot
                                   && Time.unscaledTime < _pendingLoadUntil;
                row.LoadLabel.text = loadPending ? "Точно?" : "Загрузить";

                bool deletePending = _pendingDeleteSlot == row.Slot
                                     && Time.unscaledTime < _pendingDeleteUntil;
                row.DeleteLabel.text = deletePending ? "Точно?" : "Удалить";

                if (row.Quick != null)
                {
                    row.Quick.interactable = !quick;
                    row.QuickLabel.text = quick ? "Быстрый слот" : "Сделать быстрым";
                }
            }
        }

        private void Update()
        {
            GameContext context = Game.Context;
            if ((_drawEnd > 0f || _revealEnd > 0f) && context?.Shop != null) RefreshDraw(context);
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
                    if (_current != GamePanel.Map) RefreshCurrent();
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
            else if (Input.GetKeyDown(KeyCode.I))
            {
                Show(GamePanel.Warehouse);
            }
            else if (Input.GetKeyDown(KeyCode.O))
            {
                Show(GamePanel.Finance);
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
            else if (Input.GetKeyDown(KeyCode.BackQuote))
            {
                // Mute lives on the tilde key: every letter is already taken by
                // a panel, and a sound that cannot be silenced is a nuisance.
                bool muted = context.Audio != null && !context.Audio.Muted;
                context.Audio?.SetMuted(muted);
                context.UI?.Hud?.ShowToast(muted
                    ? "Звук выключен"
                    : "Звук включён");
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

        public void OpenFinance()
        {
            Show(GamePanel.Finance);
        }

        public void OpenWarehouse()
        {
            Show(GamePanel.Warehouse);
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

        public void OpenService()
        {
            Show(GamePanel.Service);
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

            context.Audio?.PlayClick();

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
            ResetPageScroll(panel);
        }

        private void ResetPageScroll(GamePanel panel)
        {
            ScrollRect scroll = panel == GamePanel.Market
                ? _marketScroll
                : panel == GamePanel.Warehouse
                    ? _warehouseScroll
                    : null;
            if (scroll == null)
            {
                return;
            }

            // Inactive pages are first laid out while hidden, so Unity can
            // restore the list at the bottom. Always open crop tables at the
            // first row instead of showing the last crops.
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = 1f;
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            _overlay.SetActive(false);
            _current = GamePanel.None;
            _pendingSaveSlot = -1;
            _pendingLoadSlot = -1;
            _pendingDeleteSlot = -1;

            GameContext context = Game.Context;
            context?.Audio?.PlayClick();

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
            if (Game.Context?.Wallet != null) _balance.text = Format.Money(Game.Context.Wallet.Money);
            switch (_current)
            {
                case GamePanel.Shop:
                    RefreshShop();
                    break;

                case GamePanel.Market:
                    RefreshMarket();
                    break;

                case GamePanel.Warehouse:
                    RefreshWarehouse();
                    break;

                case GamePanel.Finance:
                    RefreshFinance();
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

                case GamePanel.Service:
                    RefreshService();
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
                    image.color = active ? UITheme.Green : UITheme.PaperAlt;
                }

                TextMeshProUGUI label = pair.Value.GetComponentInChildren<TextMeshProUGUI>();
                if (label != null)
                {
                    label.color = active ? UITheme.Cream : UITheme.CreamSoft;
                    label.fontStyle = active ? FontStyles.Bold : FontStyles.Normal;
                }
            }
        }

        private static bool ScrollReady(ScrollRect scroll)
        {
            return scroll != null
                   && scroll.viewport != null
                   && scroll.content != null
                   && scroll.content.rect.height > scroll.viewport.rect.height + 0.5f;
        }

        private static int CountCrops(CropDatabase crops)
        {
            if (crops == null || crops.Crops == null)
            {
                return 0;
            }

            int count = 0;
            for (int i = 0; i < crops.Crops.Length; i++)
            {
                if (crops.Crops[i] != null)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>
        /// Clipped vertical list for pages whose crop rows no longer fit on
        /// screen. The content is laid out from the top; a thin permanent
        /// scrollbar makes the hidden rows reachable with the wheel or drag.
        /// </summary>
        private static ScrollRect CreateScrollList(
            Transform parent,
            string name,
            Vector2 anchoredPosition,
            Vector2 size,
            float contentHeight,
            out RectTransform content)
        {
            var rootGo = new GameObject(
                name,
                typeof(RectTransform),
                typeof(Image),
                typeof(ScrollRect));
            var root = rootGo.GetComponent<RectTransform>();
            root.SetParent(parent, false);
            root.anchorMin = new Vector2(0f, 1f);
            root.anchorMax = new Vector2(0f, 1f);
            root.pivot = new Vector2(0f, 1f);
            root.anchoredPosition = anchoredPosition;
            root.sizeDelta = size;

            var rootImage = rootGo.GetComponent<Image>();
            rootImage.color = new Color(0f, 0f, 0f, 0f);
            rootImage.raycastTarget = true;

            var viewportGo = new GameObject(
                "Viewport",
                typeof(RectTransform),
                typeof(RectMask2D));
            var viewport = viewportGo.GetComponent<RectTransform>();
            viewport.SetParent(root, false);
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = new Vector2(0f, 2f);
            viewport.offsetMax = new Vector2(-18f, -2f);

            var contentGo = new GameObject("Content", typeof(RectTransform));
            content = contentGo.GetComponent<RectTransform>();
            content.SetParent(viewport, false);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, Mathf.Max(contentHeight, size.y));

            Image track = UITheme.CreateImage(
                root,
                "Scrollbar",
                new Vector2(1f, 0f),
                new Vector2(1f, 1f),
                new Vector2(1f, 0.5f),
                new Vector2(-4f, 0f),
                new Vector2(10f, -8f),
                UITheme.PaperDeep,
                true,
                false);
            var scrollbar = track.gameObject.AddComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;

            Image handle = UITheme.CreateImage(
                track.transform,
                "Handle",
                Vector2.zero,
                Vector2.one,
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                Vector2.zero,
                UITheme.Green,
                true,
                false);
            handle.rectTransform.offsetMin = new Vector2(1f, 2f);
            handle.rectTransform.offsetMax = new Vector2(-1f, -2f);
            scrollbar.handleRect = handle.rectTransform;
            scrollbar.targetGraphic = handle;

            var scroll = rootGo.GetComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.inertia = true;
            scroll.decelerationRate = 0.135f;
            scroll.scrollSensitivity = 35f;
            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
            scroll.verticalScrollbarSpacing = 0f;
            return scroll;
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

        private static Image CreateIcon(
            Transform parent,
            string name,
            FarmIcon icon,
            Vector2 position,
            float size,
            Vector2 anchor)
        {
            Image image = UITheme.CreateImage(
                parent,
                name,
                anchor,
                anchor,
                anchor,
                position,
                new Vector2(size, size),
                Color.white,
                false,
                false);
            image.sprite = FarmIcons.Get(icon);
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        private static Button CreateButton(
            Transform parent,
            string name,
            string label,
            Vector2 anchoredPosition,
            Vector2 size,
            Action onClick,
            FarmIcon? icon = null)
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

            button.onClick.AddListener(() => Game.Context?.Audio?.PlayClick());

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

            if (icon.HasValue)
            {
                CreateIcon(
                    rect,
                    "Icon",
                    icon.Value,
                    new Vector2(10f, 0f),
                    18f,
                    new Vector2(0f, 0.5f));
                text.rectTransform.offsetMin = new Vector2(28f, 4f);
            }

            return button;
        }
    }
}
