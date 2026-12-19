using Farm3D.Core;
using Farm3D.Economy;
using Farm3D.Fields;
using Farm3D.Player;
using Farm3D.Vehicles;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Farm3D.UI
{
    /// <summary>
    /// Dark dashboard HUD: compact farm status, context action, on-foot tool
    /// card and a graphite vehicle dashboard with a live speedometer, fuel and
    /// wear. All values are read from the live game systems. H hides the busy
    /// overlay (context, tool card, hints, toast) while the top bar and the
    /// speedometer stay on screen; F4 hides the entire interface through
    /// UIManager so open panels and the main menu are covered too.
    /// </summary>
    public sealed class HUD : MonoBehaviour
    {
        // Softer translucent panel colors: lighter and less bulky than the
        // solid theme cards used on the full-screen panels.
        private static readonly Color SoftCard = new Color32(17, 22, 19, 206);
        private static readonly Color SoftPanel = new Color32(12, 16, 14, 182);

        private TextMeshProUGUI _money;
        private TextMeshProUGUI _gain;
        private TextMeshProUGUI _date;
        private TextMeshProUGUI _clock;
        private TextMeshProUGUI _weather;
        private TextMeshProUGUI _cargo;
        private TextMeshProUGUI _stage;

        // Weather glyph of the status card: swapped with the current weather.
        private Image _weatherIcon;
        private FarmIcon _weatherIconKind;
        private TextMeshProUGUI _tool;
        private TextMeshProUGUI _context;
        private TextMeshProUGUI _hint;
        private TextMeshProUGUI _toast;
        private GameObject _toastPanel;
        private RectTransform _overlayRoot;
        private TextMeshProUGUI _ghostHint;
        private CanvasGroup _canvasGroup;
        private bool _uiHidden;
        private bool _allHidden;
        private float _refreshTimer;
        private float _toastTimer;
        private float _gainTimer;
        private Vector2 _gainBase;
        private const float GainDuration = 4.5f;

        private RectTransform _walkCard;
        private RectTransform _driveCard;
        private TextMeshProUGUI _vehicleName;
        private TextMeshProUGUI _speedValue;
        private TextMeshProUGUI _gear;
        private TextMeshProUGUI _fuelText;
        private TextMeshProUGUI _wearText;
        private TextMeshProUGUI _vehicleDetails;
        private Image _speedBar;
        private Image _fuelBar;
        private Image _wearBar;

        // Diagnostics are opt-in: F2 shows an FPS/performance card that stays
        // out of the way otherwise. It lives outside the overlay root so the
        // H key does not hide it.
        private RectTransform _diagPanel;
        private TextMeshProUGUI _diagText;
        private bool _diagVisible;
        private float _diagTimer;
        private float _fpsSmoothed;

        public string HintText => _hint != null ? _hint.text : string.Empty;
        public string StageText => _stage != null ? _stage.text : string.Empty;
        public string MoneyText => _money != null ? _money.text : string.Empty;
        public bool OverlayHidden => _uiHidden;
        public bool AllHidden => _allHidden;
        public float CanvasAlpha => _canvasGroup != null ? _canvasGroup.alpha : 1f;

        /// <summary>
        /// Visible "+N руб." sale flash, empty while nothing is shown.
        /// </summary>
        public string GainText =>
            _gain != null && _gain.gameObject.activeSelf ? _gain.text : string.Empty;
        public string DateText => _date != null ? _date.text : string.Empty;
        public string ClockText => _clock != null ? _clock.text : string.Empty;
        public string CargoText => _cargo != null ? _cargo.text : string.Empty;
        public string ToolText => _tool != null ? _tool.text : string.Empty;
        public string ContextText => _context != null ? _context.text : string.Empty;
        public string ToastText => _toast != null ? _toast.text : string.Empty;

        public static HUD Create(Transform parent)
        {
            var go = new GameObject("HUD", typeof(RectTransform), typeof(HUD));
            go.transform.SetParent(parent, false);
            var hud = go.GetComponent<HUD>();
            hud.Build();
            return hud;
        }

        private void Build()
        {
            var root = GetComponent<RectTransform>();
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            _canvasGroup = gameObject.GetComponent<CanvasGroup>();
            if (_canvasGroup == null)
            {
                _canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }

            // Always visible: the top bar and the vehicle speedometer card.
            BuildStatusCard();
            BuildStageBadge();
            BuildClock();
            BuildDriveCard();
            BuildDiagnostics();

            // Hidden by the H key: everything else lives under one overlay.
            var overlay = new GameObject("Overlay", typeof(RectTransform));
            _overlayRoot = overlay.GetComponent<RectTransform>();
            _overlayRoot.SetParent(transform, false);
            _overlayRoot.anchorMin = Vector2.zero;
            _overlayRoot.anchorMax = Vector2.one;
            _overlayRoot.offsetMin = Vector2.zero;
            _overlayRoot.offsetMax = Vector2.zero;

            BuildContextCard();
            BuildWalkCard();
            BuildToast();
            BuildGhostHint();
        }

        /// <summary>
        /// Live game clock: a small pill at the left edge, right next to the
        /// status card, so the top middle of the screen stays free.
        /// </summary>
        private void BuildClock()
        {
            RectTransform panel = CreatePanel(
                transform,
                "Clock Panel",
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(360f, -18f),
                new Vector2(168f, 30f),
                SoftPanel,
                true,
                false);

            CreateIcon(
                panel,
                "Clock Icon",
                FarmIcon.Clock,
                new Vector2(10f, 0f),
                15f,
                new Vector2(0f, 0.5f));

            _clock = CreateStretchText(
                panel,
                "Clock Text",
                "06:00 · День",
                14f,
                UITheme.Cream,
                TextAlignmentOptions.Center,
                26f);
        }

        private void BuildStatusCard()
        {
            RectTransform card = CreatePanel(
                transform,
                "Status Card",
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(18f, -18f),
                new Vector2(330f, 128f),
                SoftCard);

            CreatePanel(
                card,
                "Accent",
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 1f),
                Vector2.zero,
                new Vector2(0f, 3f),
                UITheme.Orange,
                true,
                false);

            CreateIcon(
                card,
                "Money Icon",
                FarmIcon.Coin,
                new Vector2(16f, -13f),
                28f,
                new Vector2(0f, 1f));

            _money = CreateText(
                card,
                "Money",
                "25 000 руб.",
                26f,
                UITheme.Ink,
                TextAlignmentOptions.TopLeft,
                new Vector2(50f, -12f),
                new Vector2(264f, 32f));

            // Sale income flash: sits on the same line as the wallet amount,
            // right-aligned, so "+12 400 руб." appears right next to the sum.
            _gain = CreateText(
                card,
                "Money Gain",
                "+0 руб.",
                21f,
                UITheme.Good,
                TextAlignmentOptions.TopRight,
                new Vector2(50f, -15f),
                new Vector2(264f, 28f));
            _gainBase = new Vector2(50f, -15f);
            _gain.gameObject.SetActive(false);

            CreateIcon(
                card,
                "Date Icon",
                FarmIcon.Calendar,
                new Vector2(18f, -49f),
                15f,
                new Vector2(0f, 1f));

            _date = CreateText(
                card,
                "Date",
                "01 марта · 06:00",
                12.5f,
                UITheme.CreamSoft,
                TextAlignmentOptions.TopLeft,
                new Vector2(38f, -48f),
                new Vector2(276f, 18f));

            _weatherIcon = CreateIcon(
                card,
                "Weather Icon",
                FarmIcon.Sun,
                new Vector2(18f, -67f),
                15f,
                new Vector2(0f, 1f));
            _weatherIconKind = FarmIcon.Sun;

            _weather = CreateText(
                card,
                "Weather",
                "Весна · Ясно · +14 °C",
                11f,
                UITheme.InkSoft,
                TextAlignmentOptions.TopLeft,
                new Vector2(38f, -66f),
                new Vector2(276f, 16f));

            CreateIcon(
                card,
                "Cargo Icon",
                FarmIcon.Trailer,
                new Vector2(18f, -89f),
                15f,
                new Vector2(0f, 1f));

            _cargo = CreateText(
                card,
                "Cargo",
                "Груз: 0 л / 50 000 л\nпусто",
                11f,
                UITheme.Ink,
                TextAlignmentOptions.TopLeft,
                new Vector2(38f, -88f),
                new Vector2(276f, 34f),
                true);
        }

        private void BuildStageBadge()
        {
            RectTransform badge = CreatePanel(
                transform,
                "Stage Badge",
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-18f, -18f),
                new Vector2(248f, 30f),
                SoftPanel,
                true,
                false);

            CreateIcon(
                badge,
                "Stage Icon",
                FarmIcon.Save,
                new Vector2(12f, 0f),
                18f,
                new Vector2(0f, 0.5f));

            _stage = CreateStretchText(
                badge,
                "Stage Text",
                "STAGE 9 · ПОЛИРОВКА",
                12f,
                UITheme.Cream,
                TextAlignmentOptions.Center,
                26f);

            RectTransform help = CreatePanel(
                transform,
                "Help Badge",
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-18f, -54f),
                new Vector2(248f, 24f),
                SoftPanel,
                true,
                false);

            CreateIcon(
                help,
                "Help Icon",
                FarmIcon.Help,
                new Vector2(10f, 0f),
                14f,
                new Vector2(0f, 0.5f));

            CreateStretchText(
                help,
                "Help Text",
                "F1 — помощь · F3 — сохранения",
                10.5f,
                UITheme.InkSoft,
                TextAlignmentOptions.Center,
                22f);
        }

        private void BuildContextCard()
        {
            RectTransform card = CreatePanel(
                _overlayRoot,
                "Context Card",
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(18f, 18f),
                new Vector2(470f, 132f),
                SoftCard);

            CreatePanel(
                card,
                "Accent",
                new Vector2(0f, 0f),
                new Vector2(0f, 1f),
                new Vector2(0f, 0.5f),
                Vector2.zero,
                new Vector2(3f, 0f),
                UITheme.Orange,
                true,
                false);

            CreateIcon(
                card,
                "Context Icon",
                FarmIcon.MapPin,
                new Vector2(16f, -13f),
                18f,
                new Vector2(0f, 1f));

            _context = CreateText(
                card,
                "Context Text",
                "Наведите курсор на поле",
                13.5f,
                UITheme.Ink,
                TextAlignmentOptions.TopLeft,
                new Vector2(40f, -12f),
                new Vector2(414f, 56f),
                true);

            // Key hints live here instead of a wide strip across the bottom.
            // The block is anchored to the bottom edge so a wrapped context
            // text grows towards the top and the two never overlap.
            _hint = CreateBottomText(
                card,
                "Hint Text",
                "WASD — идти · Shift — бег · F — техника · B — магазин · K — время\n1–4 — инструмент · X — сервис · F1 — помощь · H — часть UI · F4 — весь UI",
                11f,
                UITheme.InkSoft,
                new Vector2(16f, 12f),
                new Vector2(438f, 34f));
        }

        private void BuildWalkCard()
        {
            _walkCard = CreatePanel(
                _overlayRoot,
                "Walk Card",
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(-18f, 18f),
                new Vector2(250f, 62f),
                SoftCard);

            CreateText(
                _walkCard,
                "Tool Label",
                "ИНСТРУМЕНТ",
                9f,
                UITheme.InkSoft,
                TextAlignmentOptions.TopLeft,
                new Vector2(14f, -10f),
                new Vector2(222f, 12f));

            _tool = CreateText(
                _walkCard,
                "Tool Text",
                "Плуг",
                16f,
                UITheme.Ink,
                TextAlignmentOptions.TopLeft,
                new Vector2(14f, -24f),
                new Vector2(222f, 26f));
        }

        private void BuildDriveCard()
        {
            _driveCard = CreatePanel(
                transform,
                "Drive Card",
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(-18f, 18f),
                new Vector2(330f, 210f),
                SoftCard);

            CreateText(
                _driveCard,
                "Header",
                "ТЕХНИКА",
                9.5f,
                UITheme.CreamSoft,
                TextAlignmentOptions.TopLeft,
                new Vector2(14f, -10f),
                new Vector2(200f, 12f));

            _gear = CreateText(
                _driveCard,
                "Gear",
                "N",
                14f,
                UITheme.CreamSoft,
                TextAlignmentOptions.TopRight,
                new Vector2(274f, -10f),
                new Vector2(42f, 16f));

            _vehicleName = CreateText(
                _driveCard,
                "Name",
                "Трактор",
                16f,
                UITheme.Cream,
                TextAlignmentOptions.TopLeft,
                new Vector2(14f, -26f),
                new Vector2(250f, 22f));

            _speedValue = CreateText(
                _driveCard,
                "Speed",
                "0",
                44f,
                UITheme.OrangeLight,
                TextAlignmentOptions.TopLeft,
                new Vector2(14f, -46f),
                new Vector2(120f, 52f));

            CreateText(
                _driveCard,
                "Unit",
                "км/ч",
                13f,
                UITheme.CreamSoft,
                TextAlignmentOptions.TopLeft,
                new Vector2(116f, -68f),
                new Vector2(54f, 18f));

            _speedBar = CreateBar(
                _driveCard,
                "Speed Bar",
                new Vector2(14f, -108f),
                new Vector2(302f, 6f),
                new Color(0.98f, 0.94f, 0.85f, 0.12f),
                UITheme.Orange);

            CreateText(
                _driveCard,
                "Fuel Label",
                "ТОПЛИВО",
                9f,
                UITheme.CreamSoft,
                TextAlignmentOptions.TopLeft,
                new Vector2(14f, -122f),
                new Vector2(62f, 12f));

            _fuelBar = CreateBar(
                _driveCard,
                "Fuel Bar",
                new Vector2(80f, -124f),
                new Vector2(166f, 5f),
                new Color(0.98f, 0.94f, 0.85f, 0.09f),
                UITheme.GreenLight);

            _fuelText = CreateText(
                _driveCard,
                "Fuel Text",
                "180 / 200 л",
                9.5f,
                UITheme.CreamSoft,
                TextAlignmentOptions.TopRight,
                new Vector2(250f, -121f),
                new Vector2(66f, 12f));

            CreateText(
                _driveCard,
                "Wear Label",
                "ИЗНОС",
                9f,
                UITheme.CreamSoft,
                TextAlignmentOptions.TopLeft,
                new Vector2(14f, -142f),
                new Vector2(62f, 12f));

            _wearBar = CreateBar(
                _driveCard,
                "Wear Bar",
                new Vector2(80f, -144f),
                new Vector2(166f, 5f),
                new Color(0.98f, 0.94f, 0.85f, 0.09f),
                UITheme.GreenLight);

            _wearText = CreateText(
                _driveCard,
                "Wear Text",
                "0.0%",
                9.5f,
                UITheme.CreamSoft,
                TextAlignmentOptions.TopRight,
                new Vector2(250f, -141f),
                new Vector2(66f, 12f));

            _vehicleDetails = CreateText(
                _driveCard,
                "Details",
                "G — сцепить/отцепить   V — культура",
                10f,
                UITheme.CreamSoft,
                TextAlignmentOptions.TopLeft,
                new Vector2(14f, -162f),
                new Vector2(302f, 38f),
                true);

            _driveCard.gameObject.SetActive(false);
        }

        private void BuildToast()
        {
            // Toasts slide in at the right edge, under the stage badges, so
            // nothing pops over the middle of the screen.
            RectTransform panel = CreatePanel(
                _overlayRoot,
                "Toast Panel",
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-18f, -86f),
                new Vector2(400f, 38f),
                SoftPanel,
                true,
                false);

            CreatePanel(
                panel,
                "Accent",
                new Vector2(0f, 0f),
                new Vector2(0f, 1f),
                new Vector2(0f, 0.5f),
                Vector2.zero,
                new Vector2(3f, 0f),
                UITheme.Orange,
                true,
                false);

            _toast = CreateStretchText(panel, "Toast Text", string.Empty, 12.5f, UITheme.Cream,
                TextAlignmentOptions.Center, 18f);

            _toastPanel = panel.gameObject;
            _toastPanel.SetActive(false);
        }

        /// <summary>
        /// Tiny reminder shown while the overlay is hidden, so the player
        /// always knows which key brings the interface back.
        /// </summary>
        private void BuildGhostHint()
        {
            var go = new GameObject("Ghost Hint", typeof(RectTransform), typeof(TextMeshProUGUI));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(transform, false);
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 0f);
            rect.pivot = new Vector2(0f, 0f);
            rect.anchoredPosition = new Vector2(18f, 22f);
            rect.sizeDelta = new Vector2(420f, 22f);

            var tmp = go.GetComponent<TextMeshProUGUI>();
            UITheme.ConfigureText(
                tmp,
                11f,
                new Color(0.8f, 0.85f, 0.8f, 0.55f),
                TextAlignmentOptions.Left);
            tmp.text = "Интерфейс скрыт · H — показать";
            _ghostHint = tmp;
            _ghostHint.gameObject.SetActive(false);
        }

        /// <summary>
        /// Hides or shows the busy part of the HUD (context, tool card, hint,
        /// toast). The top bar and the vehicle speedometer always stay visible.
        /// </summary>
        public bool UiHidden => _uiHidden;

        /// <summary>Opt-in FPS/performance card, toggled with F2.</summary>
        public bool DiagnosticsVisible => _diagVisible;

        public void ToggleDiagnostics()
        {
            _diagVisible = !_diagVisible;
            if (_diagPanel != null)
            {
                _diagPanel.gameObject.SetActive(_diagVisible);
            }

            if (_diagVisible)
            {
                _fpsSmoothed = 1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime);
                _diagTimer = 0f;
                RefreshDiagnostics();
            }
        }

        private void BuildDiagnostics()
        {
            _diagPanel = CreatePanel(
                transform,
                "Diagnostics Panel",
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-18f, -86f),
                new Vector2(252f, 178f),
                SoftCard,
                true,
                false);

            _diagText = CreateStretchText(
                _diagPanel,
                "Diagnostics Text",
                string.Empty,
                11f,
                UITheme.InkSoft,
                TextAlignmentOptions.TopLeft,
                12f);

            _diagPanel.gameObject.SetActive(false);
        }

        private void RefreshDiagnostics()
        {
            if (_diagText == null)
            {
                return;
            }

            float dt = Mathf.Max(0.0001f, Time.unscaledDeltaTime);
            float instantFps = 1f / dt;
            _fpsSmoothed = Mathf.Lerp(_fpsSmoothed, instantFps, 0.15f);

            int renderers = 0;
            int colliders = 0;
            if (Game.Context != null && Game.Context.Root != null)
            {
                renderers = Game.Context.Root.GetComponentsInChildren<Renderer>(true).Length;
                colliders = Game.Context.Root.GetComponentsInChildren<Collider>(true).Length;
            }

            _diagText.text = "FPS " + Mathf.RoundToInt(_fpsSmoothed)
                             + " · " + (1000f / Mathf.Max(1f, _fpsSmoothed)).ToString("F1") + " мс\n"
                             + "рендереров " + renderers + " · коллайдеров " + colliders + "\n"
                             + "объектов сцены " + (Game.Context?.Root != null
                                 ? Game.Context.Root.GetComponentsInChildren<Transform>(true).Length
                                 : 0) + "\n"
                             + "Unity " + Application.unityVersion + "\n"
                             + Screen.width + "×" + Screen.height
                             + " · " + (Application.isBatchMode ? "batch" : "play") + "\n"
                             + "F2 — скрыть статистику";
        }

        public void ToggleOverlay()
        {
            _uiHidden = !_uiHidden;
            if (_overlayRoot != null)
            {
                _overlayRoot.gameObject.SetActive(!_uiHidden);
            }

            if (_ghostHint != null)
            {
                _ghostHint.gameObject.SetActive(_uiHidden);
            }
        }

        /// <summary>
        /// F4 global hide: the HUD root stays active, its CanvasGroup becomes
        /// transparent and non-interactive. The H overlay state is left alone
        /// so restoring F4 returns the exact previous layout.
        /// </summary>
        public void SetAllHidden(bool hidden)
        {
            _allHidden = hidden;
            if (_canvasGroup == null)
            {
                _canvasGroup = gameObject.GetComponent<CanvasGroup>();
                if (_canvasGroup == null)
                {
                    _canvasGroup = gameObject.AddComponent<CanvasGroup>();
                }
            }

            _canvasGroup.alpha = hidden ? 0f : 1f;
            _canvasGroup.interactable = !hidden;
            _canvasGroup.blocksRaycasts = !hidden;
        }

        /// <summary>
        /// Compatibility wrapper: the whole-interface toggle is owned by
        /// UIManager so it also reaches an open panel or the main menu while
        /// this HUD object is inactive.
        /// </summary>
        public void ToggleAll()
        {
            UIManager ui = Game.Context != null ? Game.Context.UI : null;
            if (ui != null)
            {
                ui.ToggleAll();
                return;
            }

            SetAllHidden(!_allHidden);
        }

        private void Update()
        {
            if (Game.Context == null)
            {
                return;
            }

            if (Input.GetKeyDown(KeyCode.H))
            {
                ToggleOverlay();
            }

            if (Input.GetKeyDown(KeyCode.F2))
            {
                ToggleDiagnostics();
            }

            if (_diagVisible)
            {
                _diagTimer -= Time.unscaledDeltaTime;
                if (_diagTimer <= 0f)
                {
                    _diagTimer = 0.25f;
                    RefreshDiagnostics();
                }
            }

            _refreshTimer -= Time.unscaledDeltaTime;
            if (_refreshTimer <= 0f)
            {
                _refreshTimer = 0.2f;
                RefreshAll();
            }

            RefreshClock();
            UpdateToast();
            UpdateMoneyGain();
        }

        /// <summary>
        /// Rebuilds the live clock text every frame so the farm clock moves in
        /// real time instead of waiting for the slower status refresh.
        /// </summary>
        private void RefreshClock()
        {
            GameContext context = Game.Context;
            if (context == null || context.Clock == null || _clock == null)
            {
                return;
            }

            _clock.text = context.Clock.ClockText + " · " + context.Clock.TimeOfDayName;
        }

        public void ShowToast(string message, float duration = 4f)
        {
            if (_toast == null || string.IsNullOrEmpty(message))
            {
                return;
            }

            _toast.text = message;
            _toastTimer = Mathf.Max(0.5f, duration);
            _toastPanel.SetActive(true);
        }

        /// <summary>
        /// Flashes the sale income right next to the wallet amount in the
        /// status card: the money line alone is hard to notice mid-drive.
        /// </summary>
        public void ShowMoneyGain(int amount)
        {
            if (_gain == null || amount <= 0)
            {
                return;
            }

            _gain.text = "+" + Format.Money(amount);
            _gain.color = UITheme.Good;
            ((RectTransform)_gain.transform).anchoredPosition = _gainBase;
            _gain.gameObject.SetActive(true);
            _gainTimer = GainDuration;
        }

        private void UpdateMoneyGain()
        {
            if (_gain == null || !_gain.gameObject.activeSelf)
            {
                return;
            }

            _gainTimer -= Time.unscaledDeltaTime;
            if (_gainTimer <= 0f)
            {
                _gain.gameObject.SetActive(false);
                return;
            }

            // Slowly drifts up and fades out during the last second.
            float progress = 1f - Mathf.Clamp01(_gainTimer / GainDuration);
            ((RectTransform)_gain.transform).anchoredPosition =
                _gainBase + new Vector2(0f, progress * 12f);
            Color color = UITheme.Good;
            color.a = Mathf.Clamp01(_gainTimer / 1.1f);
            _gain.color = color;
        }

        public void RefreshNow()
        {
            RefreshAll();
        }

        private void RefreshAll()
        {
            RefreshStatus();
            RefreshTool();
            RefreshContext();
        }

        private void RefreshStatus()
        {
            GameContext context = Game.Context;
            if (context == null || context.Wallet == null || context.Clock == null)
            {
                return;
            }

            _money.text = Format.Money(context.Wallet.Money);
            _date.text = context.Clock.DateText;
            _weather.text = context.Clock.SeasonName
                            + " · "
                            + (context.Environment != null
                                ? context.Environment.WeatherName
                                : "Ясно")
                            + " · "
                            + (context.Environment != null
                                ? context.Environment.TemperatureC
                                : 14)
                            + " °C";
            SetWeatherIcon(
                context.Environment != null
                    ? context.Environment.CurrentWeather
                    : FarmWeather.Clear);

            if (context.Cargo != null)
            {
                string details = context.Cargo.Describe(context.Crops);
                CargoHold trailerCargo = context.Vehicles != null && context.Vehicles.Trailer != null
                    ? context.Vehicles.Trailer.Cargo
                    : null;

                if (trailerCargo != null && trailerCargo.TotalLiters > 0f)
                {
                    details = "Прицеп: "
                              + Format.Liters(trailerCargo.TotalLiters)
                              + " · "
                              + trailerCargo.Describe(context.Crops);
                }

                _cargo.text = "Груз: "
                              + Format.Liters(context.Cargo.TotalLiters)
                              + " / "
                              + Format.Liters(context.Cargo.CapacityL)
                              + "\n"
                              + details;
            }
        }

        private void RefreshTool()
        {
            GameContext context = Game.Context;
            bool driving = context != null
                           && context.Vehicles != null
                           && context.Vehicles.IsDriving;

            _walkCard.gameObject.SetActive(!driving);
            _driveCard.gameObject.SetActive(driving);

            if (driving)
            {
                VehicleController vehicle = context.Vehicles.ActiveVehicle;
                _tool.text = vehicle != null ? vehicle.DisplayName : "Техника";
                _hint.text = "W/S — газ и тормоз · A/D — руль · G — сцепить · F — выйти\n"
                             + "Space — работа · V — культура · P — продать · O — финансы · H — часть UI · F4 — весь UI";
                RefreshDashboard(context, vehicle);
                return;
            }

            _tool.text = context != null && context.Interaction != null
                ? context.Interaction.ToolShortText
                : "—";
            _hint.text = "WASD — идти · Shift — бег · F — техника · B — магазин · I — склад\n"
                         + "1–4 — инструмент · K — время · X — СТО · F1 — помощь · H — часть UI · F4 — весь UI";
        }

        private void RefreshDashboard(GameContext context, VehicleController vehicle)
        {
            if (vehicle == null)
            {
                return;
            }

            _vehicleName.text = vehicle.DisplayName;
            _speedValue.text = Mathf.RoundToInt(vehicle.SpeedKmh).ToString();
            _gear.text = vehicle.SpeedMps < -0.1f
                ? "R"
                : vehicle.SpeedKmh < 0.5f
                    ? "N"
                    : "D";
            _gear.color = vehicle.SpeedMps < -0.1f ? UITheme.OrangeLight : UITheme.CreamSoft;

            SetBar(_speedBar, Mathf.Clamp01(vehicle.SpeedKmh / 40f));
            SetBar(_fuelBar, vehicle.FuelCapacityL > 0f ? vehicle.FuelL / vehicle.FuelCapacityL : 0f);
            SetBar(_wearBar, 1f - vehicle.WearPercent / 100f);
            _fuelBar.color = vehicle.FuelL / Mathf.Max(1f, vehicle.FuelCapacityL) < 0.2f
                ? UITheme.Bad
                : UITheme.GreenLight;
            _wearBar.color = vehicle.WearPercent > 70f ? UITheme.Bad : UITheme.GreenLight;
            _fuelText.text = Mathf.RoundToInt(vehicle.FuelL)
                             + " / "
                             + Mathf.RoundToInt(vehicle.FuelCapacityL)
                             + " л";
            _wearText.text = vehicle.WearText;

            if (vehicle == context.Vehicles.Tractor)
            {
                ImplementController implement = context.Vehicles.ActiveImplement;
                CropDefinition crop = context.Vehicles.SelectedCrop;
                if (implement != null)
                {
                    _vehicleDetails.text = implement.WorkLabel
                                           + " · "
                                           + (crop != null ? crop.DisplayName : "нет культуры")
                                           + "\nSpace — "
                                           + (implement.Lowered ? "поднять" : "опустить")
                                           + "   G — отцепить   V — культура";
                }
                else
                {
                    _vehicleDetails.text = "Орудие не сцеплено\nСдайте назад вплотную к прицепу или орудию, затем G";
                }
            }
            else if (vehicle == context.Vehicles.Combine)
            {
                CombineHarvester harvester = vehicle.GetComponent<CombineHarvester>();
                if (harvester != null)
                {
                    _vehicleDetails.text = "Бункер: "
                                           + Format.Liters(harvester.Tank.TotalLiters)
                                           + " / "
                                           + Format.Liters(harvester.Tank.CapacityL)
                                           + "\nU — выгрузить в прицеп   Space — жатка";
                }
            }
            else
            {
                _vehicleDetails.text = "G — сцепить/отцепить прицеп\nP — продать урожай у точки продажи";
            }
        }

        private void RefreshContext()
        {
            GameContext context = Game.Context;
            if (context == null)
            {
                return;
            }

            if (context.Vehicles != null && context.Vehicles.IsDriving)
            {
                VehicleController active = context.Vehicles.ActiveVehicle;
                if (context.ServiceStation != null
                    && active != null
                    && context.ServiceStation.IsInRange(active.transform.position))
                {
                    _context.text = context.ServiceStation.GetDrivingPrompt(active);
                    return;
                }

                if (context.StoragePoint != null
                    && active != null
                    && context.StoragePoint.IsInRange(active.transform.position))
                {
                    _context.text = context.StoragePoint.GetDrivingPrompt();
                    return;
                }

                _context.text = context.Vehicles.ContextText;
                return;
            }

            if (context.Player != null)
            {
                SellPoint salesPoint = context.FindSalesPoint(
                    context.Player.transform.position,
                    1f);
                if (salesPoint != null)
                {
                    _context.text = salesPoint.GetPrompt();
                    return;
                }
            }

            if (context.ShopPoint != null && context.ShopPoint.PlayerInRange)
            {
                _context.text = context.ShopPoint.GetPrompt();
                return;
            }

            if (context.ServiceStation != null && context.ServiceStation.PlayerInRange)
            {
                _context.text = context.ServiceStation.GetPrompt();
                return;
            }

            if (context.StoragePoint != null && context.StoragePoint.PlayerInRange)
            {
                _context.text = context.StoragePoint.GetPrompt();
                return;
            }

            if (context.Vehicles != null && !string.IsNullOrEmpty(context.Vehicles.FootPrompt))
            {
                _context.text = context.Vehicles.FootPrompt;
                return;
            }

            _context.text = context.Interaction != null
                ? context.Interaction.HoverText
                : "Наведите курсор на поле";
        }

        private void UpdateToast()
        {
            if (_toastPanel == null || !_toastPanel.activeSelf)
            {
                return;
            }

            _toastTimer -= Time.unscaledDeltaTime;
            if (_toastTimer <= 0f)
            {
                _toastPanel.SetActive(false);
            }
        }

        private static void SetBar(Image fill, float value)
        {
            if (fill == null)
            {
                return;
            }

            RectTransform rect = fill.rectTransform;
            value = Mathf.Clamp01(value);
            float width = value <= 0.01f ? 0f : Mathf.Max(0.04f, value);
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(width, 1f);
            rect.offsetMin = new Vector2(2f, 2f);
            rect.offsetMax = new Vector2(width > 0.99f ? -2f : 0f, -2f);
        }

        private static Image CreateBar(
            Transform parent,
            string name,
            Vector2 position,
            Vector2 size,
            Color background,
            Color fill)
        {
            RectTransform backgroundRect = CreatePanel(
                parent,
                name,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                position,
                size,
                background,
                true,
                false);

            Image fillImage = UITheme.CreateImage(
                backgroundRect,
                "Fill",
                Vector2.zero,
                Vector2.one,
                new Vector2(0f, 0.5f),
                Vector2.zero,
                Vector2.zero,
                fill,
                true,
                false);
            fillImage.raycastTarget = false;
            SetBar(fillImage, 0f);
            return fillImage;
        }

        /// <summary>
        /// Small farm glyph placed inside a card: a square UI image filled
        /// with a cached code-generated sprite, never a raycast target.
        /// </summary>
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

        private void SetWeatherIcon(FarmWeather weather)
        {
            if (_weatherIcon == null)
            {
                return;
            }

            FarmIcon kind = FarmIcons.ForWeather(weather);
            if (kind == _weatherIconKind && _weatherIcon.sprite != null)
            {
                return;
            }

            _weatherIconKind = kind;
            _weatherIcon.sprite = FarmIcons.Get(kind);
        }

        private static RectTransform CreatePanel(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 position,
            Vector2 size,
            Color color,
            bool rounded = true,
            bool shadow = true)
        {
            Image image = UITheme.CreateImage(
                parent,
                name,
                anchorMin,
                anchorMax,
                pivot,
                position,
                size,
                color,
                rounded,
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
            Vector2 position,
            Vector2 sizeDelta,
            bool wrap = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = sizeDelta;

            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            return UITheme.ConfigureText(tmp, size, color, alignment, wrap);
        }

        /// <summary>
        /// Text pinned to the bottom-left corner of its panel: extra wrapped
        /// lines grow upwards, so a long prompt above can never overlap it.
        /// </summary>
        private static TextMeshProUGUI CreateBottomText(
            Transform parent,
            string name,
            string text,
            float size,
            Color color,
            Vector2 position,
            Vector2 sizeDelta)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 0f);
            rect.pivot = new Vector2(0f, 0f);
            rect.anchoredPosition = position;
            rect.sizeDelta = sizeDelta;

            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            return UITheme.ConfigureText(tmp, size, color, TextAlignmentOptions.BottomLeft, true);
        }

        private static TextMeshProUGUI CreateStretchText(
            Transform parent,
            string name,
            string text,
            float size,
            Color color,
            TextAlignmentOptions alignment,
            float horizontalPadding = 12f,
            bool wrap = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(horizontalPadding, 4f);
            rect.offsetMax = new Vector2(-horizontalPadding, -4f);

            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            return UITheme.ConfigureText(tmp, size, color, alignment, wrap);
        }
    }
}
