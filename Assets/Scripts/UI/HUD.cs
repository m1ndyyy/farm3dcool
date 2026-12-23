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
        private static readonly Color SoftCard = new Color32(14, 33, 37, 238);
        private static readonly Color SoftPanel = new Color32(21, 44, 47, 237);

        private TextMeshProUGUI _money;
        private TextMeshProUGUI _gain;
        private TextMeshProUGUI _date;
        private TextMeshProUGUI _clock;
        private TextMeshProUGUI _weather;
        private TextMeshProUGUI _cargo;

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
            BuildShortcuts();
            BuildToast();
            BuildGhostHint();
        }

        private static readonly Vector2 TopLeft = new Vector2(0, 1);

        private void BuildClock()
        {
            var panel = CreatePanel(transform, "Clock Panel", Vector2.one, Vector2.one, Vector2.one,
                new Vector2(-26, -24), new Vector2(383, 94), SoftCard);
            _weatherIcon = CreateIcon(panel,"Weather Icon",FarmIcon.Sun,new Vector2(18,-21),52,TopLeft);
            _weatherIconKind = FarmIcon.Sun;
            _clock = CreateText(panel,"Clock Text","",29,UITheme.Cream,TextAlignmentOptions.Left,
                new Vector2(86,-9),new Vector2(98,39));
            _clock.fontStyle = FontStyles.Bold;
            _date = CreateText(panel,"Date","",17,UITheme.Ink,TextAlignmentOptions.Right,
                new Vector2(182,-10),new Vector2(181,39));
            _weather = CreateText(panel,"Weather","",17,UITheme.CreamSoft,TextAlignmentOptions.Left,
                new Vector2(87,-49),new Vector2(282,30));
        }

        private void BuildStatusCard()
        {
            var card = CreatePanel(transform,"Status Card",TopLeft,TopLeft,TopLeft,
                new Vector2(26,-24),new Vector2(333,94),SoftCard);
            CreateIcon(card,"Money Icon",FarmIcon.Coin,new Vector2(16,-12),34,TopLeft);
            _money = CreateText(card,"Money","",28,UITheme.OrangeLight,TextAlignmentOptions.Left,
                new Vector2(62,-7),new Vector2(257,43));
            _money.fontStyle = FontStyles.Bold;
            CreateIcon(card,"Cargo Icon",FarmIcon.Trailer,new Vector2(21,-56),24,TopLeft);
            _cargo = CreateText(card,"Cargo","",16,UITheme.CreamSoft,TextAlignmentOptions.Left,
                new Vector2(62,-50),new Vector2(258,36));
            _cargo.overflowMode = TextOverflowModes.Ellipsis;
            _gainBase = new Vector2(30,-134);
            _gain = CreateText(transform,"Money Gain","",24,UITheme.Good,TextAlignmentOptions.TopLeft,
                _gainBase,new Vector2(320,35));
            _gain.fontStyle = FontStyles.Bold;
            _gain.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(1,-2);
            _gain.gameObject.SetActive(false);
        }

        private void BuildContextCard()
        {
            var card = CreatePanel(_overlayRoot,"Context Card",Vector2.zero,Vector2.zero,Vector2.zero,
                new Vector2(26,24),new Vector2(490,122),SoftCard);
            CreateIcon(card,"Location",FarmIcon.MapPin,new Vector2(15,-18),25,TopLeft);
            _context = CreateText(card,"Context Text","",17,UITheme.Ink,TextAlignmentOptions.Left,
                new Vector2(49,-8),new Vector2(425,65),true);
            _context.enableAutoSizing = true;
            _context.fontSizeMin = 13;
            _context.fontSizeMax = 18;
            CreatePanel(card,"Rule",TopLeft,TopLeft,TopLeft,new Vector2(18,-76),
                new Vector2(454,1),UITheme.PaperDeep,false,false);
            _hint = CreateBottomText(card,"Hint Text","",14,UITheme.InkSoft,
                new Vector2(18,12),new Vector2(462,24));
        }

        private void BuildShortcuts()
        {
            var bottom = new Vector2(.5f,0);
            var dock = CreatePanel(_overlayRoot,"Quick actions",bottom,bottom,bottom,
                new Vector2(0,24),new Vector2(602,82),SoftCard);
            void Shortcut(int index, string title, string key, FarmIcon icon, GamePanel page)
            {
                var item = CreatePanel(dock,title,TopLeft,TopLeft,TopLeft,
                    new Vector2(8 + 98 * index,-7),new Vector2(94,68),UITheme.PaperAlt,true,false);
                var button = item.gameObject.AddComponent<Button>();
                button.targetGraphic = item.GetComponent<Image>();
                var colors = button.colors;
                colors.highlightedColor = new Color(.52f,1f,.77f);
                colors.colorMultiplier = 1.5f;
                colors.normalColor = colors.selectedColor = Color.white * .8f;
                button.colors = colors;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                button.onClick.AddListener(() => Game.Context?.UI?.Panels?.Show(page));
                CreateIcon(item,"Symbol",icon,new Vector2(18,-7),30,TopLeft);
                CreateText(item,"Key",key,15,UITheme.OrangeLight,TextAlignmentOptions.Center,
                    new Vector2(51,-7),new Vector2(27,30)).fontStyle = FontStyles.Bold;
                CreateText(item,"Action",title,15,UITheme.Cream,TextAlignmentOptions.Center,
                    new Vector2(0,-38),new Vector2(94,25));
            }
            Shortcut(0,"Магазин","B",FarmIcon.Tractor,GamePanel.Shop);
            Shortcut(1,"Рынок","J",FarmIcon.Wheat,GamePanel.Market);
            Shortcut(2,"Склад","I",FarmIcon.Silo,GamePanel.Warehouse);
            Shortcut(3,"Карта","M",FarmIcon.MapPin,GamePanel.Map);
            Shortcut(4,"Помощь","F1",FarmIcon.Help,GamePanel.Help);
            Shortcut(5,"Сейвы","F3",FarmIcon.Save,GamePanel.Saves);
        }

        private void BuildWalkCard()
        {
            var corner = new Vector2(1,0);
            _walkCard = CreatePanel(_overlayRoot,"Walk Card",corner,corner,corner,
                new Vector2(-26,24),new Vector2(320,82),SoftCard);
            CreateIcon(_walkCard,"Tool",FarmIcon.Gear,new Vector2(18,-24),34,TopLeft);
            CreateText(_walkCard,"Tool Label","ИНСТРУМЕНТ    1–4",14,UITheme.OrangeLight,
                TextAlignmentOptions.Left,new Vector2(67,-11),new Vector2(230,23));
            _tool = CreateText(_walkCard,"Tool Text","",21,UITheme.Ink,TextAlignmentOptions.Left,
                new Vector2(66,-33),new Vector2(242,38));
            _tool.enableAutoSizing = true;
            _tool.fontSizeMin = 14;
            _tool.fontSizeMax = 21;
        }

        private void BuildDriveCard()
        {
            var corner = new Vector2(1,0);
            _driveCard = CreatePanel(transform,"Drive Card",corner,corner,corner,
                new Vector2(-26,24),new Vector2(360,250),SoftCard);
            _vehicleName = CreateText(_driveCard,"Name","",20,UITheme.Cream,TextAlignmentOptions.Left,
                new Vector2(20,-12),new Vector2(272,32));
            var gear = CreatePanel(_driveCard,"Transmission",TopLeft,TopLeft,TopLeft,
                new Vector2(301,-12),new Vector2(39,34),UITheme.PaperDeep,true,false);
            _gear = CreateStretchText(gear,"Gear","N",19,UITheme.Cream,TextAlignmentOptions.Center,2);
            _speedValue = CreateText(_driveCard,"Speed","0",52,UITheme.OrangeLight,TextAlignmentOptions.Left,
                new Vector2(18,-42),new Vector2(115,63));
            _speedValue.fontStyle = FontStyles.Bold;
            CreateText(_driveCard,"Unit","км/ч",18,UITheme.CreamSoft,TextAlignmentOptions.Left,
                new Vector2(123,-66),new Vector2(75,30));
            _speedBar = CreateBar(_driveCard,"Speed Bar",new Vector2(20,-108),new Vector2(320,7),
                UITheme.PaperDeep,UITheme.Orange);
            TextMeshProUGUI Gauge(string label, FarmIcon icon, int y, out Image bar)
            {
                CreateIcon(_driveCard,label,icon,new Vector2(19,y),22,TopLeft);
                CreateText(_driveCard,label + " label",label,15,UITheme.Ink,
                    TextAlignmentOptions.Left,new Vector2(48,y),new Vector2(88,22));
                bar = CreateBar(_driveCard,label + " bar",new Vector2(123,y - 8),new Vector2(104,7),
                    UITheme.PaperDeep,UITheme.GreenLight);
                return CreateText(_driveCard,label + " value","",15,UITheme.Ink,TextAlignmentOptions.Right,
                    new Vector2(231,y),new Vector2(109,22));
            }
            _fuelText = Gauge("Топливо",FarmIcon.Fuel,-127,out _fuelBar);
            _wearText = Gauge("Износ",FarmIcon.Wrench,-157,out _wearBar);
            _vehicleDetails = CreateText(_driveCard,"Details","",15,UITheme.CreamSoft,TextAlignmentOptions.Left,
                new Vector2(20,-186),new Vector2(320,55),true);
            _vehicleDetails.enableAutoSizing = true;
            _vehicleDetails.fontSizeMin = 12;
            _vehicleDetails.fontSizeMax = 15;
            _driveCard.gameObject.SetActive(false);
        }

        private void BuildToast()
        {
            // Toasts slide in at the right edge, under the help badge, so
            // nothing pops over the middle of the screen.
            RectTransform panel = CreatePanel(
                _overlayRoot,
                "Toast Panel",
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-26f, -130f),
                new Vector2(460f, 74f),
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

            _toast = CreateStretchText(panel, "Toast Text", string.Empty, 16f, UITheme.Cream,
                TextAlignmentOptions.Center, 18f, true);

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
                new Vector2(-26f, -220f),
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

            _clock.text = context.Clock.ClockText;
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
            RefreshClock();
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
            _date.text = $"{context.Clock.Day:00} {context.Clock.MonthName} · Год {context.Clock.Year}";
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

                _cargo.text = trailerCargo != null && trailerCargo.TotalLiters > 0f
                    ? details : context.Cargo.TotalLiters > 0f ? details
                    : "Груз   " + Format.Liters(0) + " / " + Format.Liters(context.Cargo.CapacityL);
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
                _hint.text = "W/S — ход     F — выйти     H — подсказки     F4 — интерфейс";
                RefreshDashboard(context, vehicle);
                return;
            }

            _tool.text = context != null && context.Interaction != null
                ? context.Interaction.ToolShortText
                : "—";
            _hint.text = "WASD — идти    Shift — бег    H — подсказки    F4 — интерфейс";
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

            SetBar(_speedBar, Mathf.Clamp01(vehicle.SpeedKmh / (vehicle.MaxSpeedMps * 3.6f)));
            SetBar(_fuelBar, vehicle.FuelCapacityL > 0f ? vehicle.FuelL / vehicle.FuelCapacityL : 0f);
            SetBar(_wearBar, vehicle.WearPercent / 100f);
            _fuelBar.color = vehicle.FuelL / Mathf.Max(1f, vehicle.FuelCapacityL) < 0.2f
                ? UITheme.Bad
                : UITheme.GreenLight;
            _wearBar.color = vehicle.WearPercent > 70f ? UITheme.Bad : UITheme.GreenLight;
            _fuelText.text = Mathf.RoundToInt(vehicle.FuelL)
                             + " / "
                             + Mathf.RoundToInt(vehicle.FuelCapacityL)
                             + " л";
            _wearText.text = vehicle.WearText;

            var harvester = vehicle.GetComponent<CombineHarvester>();
            if (vehicle == context.Vehicles.Car)
            {
                _vehicleDetails.text = "Ламба V12    ·    F — выйти";
            }
            else if (harvester == null)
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
            else
            {
                float fill = harvester.Tank.TotalLiters / Mathf.Max(1f, harvester.Tank.CapacityL);
                _vehicleDetails.text = "Бункер   " + Mathf.FloorToInt(fill * 100) + "%    "
                    + Format.Liters(harvester.Tank.TotalLiters) + " / " + Format.Liters(harvester.Tank.CapacityL)
                    + "\nU — выгрузить     Space — жатка";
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
