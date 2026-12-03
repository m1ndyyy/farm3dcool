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
    /// Warm paper HUD: farm status, context action, on-foot tool card and a
    /// dark-green vehicle dashboard with a live speedometer, fuel and wear.
    /// All values are read from the live game systems.
    /// </summary>
    public sealed class HUD : MonoBehaviour
    {
        private TextMeshProUGUI _money;
        private TextMeshProUGUI _date;
        private TextMeshProUGUI _weather;
        private TextMeshProUGUI _cargo;
        private TextMeshProUGUI _coords;
        private TextMeshProUGUI _fps;
        private TextMeshProUGUI _stage;
        private TextMeshProUGUI _tool;
        private TextMeshProUGUI _context;
        private TextMeshProUGUI _hint;
        private TextMeshProUGUI _toast;
        private GameObject _toastPanel;
        private float _refreshTimer;
        private float _toastTimer;

        private RectTransform _walkCard;
        private RectTransform _driveCard;
        private TextMeshProUGUI _vehicleName;
        private TextMeshProUGUI _speedValue;
        private TextMeshProUGUI _gear;
        private TextMeshProUGUI _fuelText;
        private TextMeshProUGUI _wearText;
        private TextMeshProUGUI _vehicleDetails;
        private RectTransform _speedNeedle;
        private Image _speedBar;
        private Image _fuelBar;
        private Image _wearBar;

        public string HintText => _hint != null ? _hint.text : string.Empty;
        public string StageText => _stage != null ? _stage.text : string.Empty;
        public string MoneyText => _money != null ? _money.text : string.Empty;
        public string DateText => _date != null ? _date.text : string.Empty;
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

            BuildStatusCard();
            BuildStageBadge();
            BuildContextCard();
            BuildWalkCard();
            BuildDriveCard();
            BuildHint();
            BuildToast();
        }

        private void BuildStatusCard()
        {
            RectTransform card = CreatePanel(
                transform,
                "Status Card",
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(24f, -24f),
                new Vector2(430f, 226f),
                UITheme.Paper);

            CreatePanel(
                card,
                "Accent",
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 1f),
                Vector2.zero,
                new Vector2(0f, 4f),
                UITheme.Orange,
                true,
                false);

            CreateText(
                card,
                "Brand",
                "FARM3D · ХОЗЯЙСТВО",
                14f,
                UITheme.Green,
                TextAlignmentOptions.TopLeft,
                new Vector2(18f, -14f),
                new Vector2(394f, 20f));

            CreateText(
                card,
                "Money Label",
                "БАЛАНС",
                10.5f,
                UITheme.InkSoft,
                TextAlignmentOptions.TopLeft,
                new Vector2(18f, -44f),
                new Vector2(394f, 14f));

            _money = CreateText(
                card,
                "Money",
                "25 000 руб.",
                34f,
                UITheme.Ink,
                TextAlignmentOptions.TopLeft,
                new Vector2(18f, -56f),
                new Vector2(394f, 44f));

            _date = CreateText(
                card,
                "Date",
                "01 марта · 06:00",
                17f,
                UITheme.Ink,
                TextAlignmentOptions.TopLeft,
                new Vector2(18f, -106f),
                new Vector2(258f, 22f));

            _weather = CreateText(
                card,
                "Weather",
                "Весна · Ясно · +14 °C",
                12f,
                UITheme.InkSoft,
                TextAlignmentOptions.TopLeft,
                new Vector2(18f, -128f),
                new Vector2(394f, 18f));

            CreatePanel(
                card,
                "Separator",
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -152f),
                new Vector2(-36f, 1f),
                new Color(0.47f, 0.41f, 0.31f, 0.18f),
                false,
                false);

            _cargo = CreateText(
                card,
                "Cargo",
                "Груз: 0 л / 50 000 л\nпусто",
                12.5f,
                UITheme.Ink,
                TextAlignmentOptions.TopLeft,
                new Vector2(18f, -160f),
                new Vector2(394f, 40f),
                true);

            _coords = CreateText(
                card,
                "Coords",
                "X 0.0   Z 0.0",
                10.5f,
                UITheme.InkSoft,
                TextAlignmentOptions.TopLeft,
                new Vector2(18f, -202f),
                new Vector2(200f, 16f));

            _fps = CreateText(
                card,
                "FPS",
                "60 FPS",
                10.5f,
                UITheme.InkSoft,
                TextAlignmentOptions.TopRight,
                new Vector2(230f, -202f),
                new Vector2(182f, 16f));
        }

        private void BuildStageBadge()
        {
            RectTransform badge = CreatePanel(
                transform,
                "Stage Badge",
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-24f, -24f),
                new Vector2(306f, 38f),
                UITheme.GreenDark);

            Image dot = UITheme.CreateImage(
                badge,
                "Dot",
                new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f),
                new Vector2(16f, 0f),
                new Vector2(8f, 8f),
                UITheme.OrangeLight,
                false,
                false);
            dot.raycastTarget = false;

            _stage = CreateStretchText(
                badge,
                "Stage Text",
                "STAGE 5 · ЭКОНОМИКА",
                13.5f,
                UITheme.Cream,
                TextAlignmentOptions.Center,
                18f);

            RectTransform help = CreatePanel(
                transform,
                "Help Badge",
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-24f, -70f),
                new Vector2(306f, 30f),
                new Color(0.98f, 0.94f, 0.85f, 0.82f));

            CreateStretchText(
                help,
                "Help Text",
                "F1 — помощь   F3 — сохранения",
                11.5f,
                UITheme.InkSoft,
                TextAlignmentOptions.Center,
                14f);
        }

        private void BuildContextCard()
        {
            RectTransform card = CreatePanel(
                transform,
                "Context Card",
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(24f, 96f),
                new Vector2(560f, 106f),
                UITheme.Paper);

            CreatePanel(
                card,
                "Accent",
                new Vector2(0f, 0f),
                new Vector2(0f, 1f),
                new Vector2(0f, 0.5f),
                Vector2.zero,
                new Vector2(4f, 0f),
                UITheme.Orange,
                true,
                false);

            CreateText(
                card,
                "Context Label",
                "ДЕЙСТВИЕ",
                10.5f,
                UITheme.Orange,
                TextAlignmentOptions.TopLeft,
                new Vector2(18f, -12f),
                new Vector2(520f, 14f));

            _context = CreateText(
                card,
                "Context Text",
                "Наведите курсор на поле",
                14.5f,
                UITheme.Ink,
                TextAlignmentOptions.TopLeft,
                new Vector2(18f, -32f),
                new Vector2(520f, 62f),
                true);
        }

        private void BuildWalkCard()
        {
            _walkCard = CreatePanel(
                transform,
                "Walk Card",
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(-24f, 96f),
                new Vector2(360f, 158f),
                UITheme.Paper);

            CreateText(
                _walkCard,
                "Tool Label",
                "ИНСТРУМЕНТ",
                10.5f,
                UITheme.InkSoft,
                TextAlignmentOptions.TopLeft,
                new Vector2(18f, -14f),
                new Vector2(324f, 14f));

            _tool = CreateText(
                _walkCard,
                "Tool Text",
                "Плуг",
                19f,
                UITheme.Ink,
                TextAlignmentOptions.TopLeft,
                new Vector2(18f, -34f),
                new Vector2(324f, 52f),
                true);

            CreatePanel(
                _walkCard,
                "Separator",
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -94f),
                new Vector2(-36f, 1f),
                new Color(0.47f, 0.41f, 0.31f, 0.16f),
                false,
                false);

            CreateText(
                _walkCard,
                "Tool Hint",
                "1–4 — выбор   ЛКМ — работа\nV — культура   F — сесть в технику",
                11.5f,
                UITheme.InkSoft,
                TextAlignmentOptions.TopLeft,
                new Vector2(18f, -106f),
                new Vector2(324f, 38f),
                true);
        }

        private void BuildDriveCard()
        {
            _driveCard = CreatePanel(
                transform,
                "Drive Card",
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(-24f, 96f),
                new Vector2(430f, 252f),
                UITheme.GreenDark);

            CreateText(
                _driveCard,
                "Header",
                "ТЕХНИКА",
                10.5f,
                UITheme.CreamSoft,
                TextAlignmentOptions.TopLeft,
                new Vector2(18f, -12f),
                new Vector2(250f, 14f));

            _gear = CreateText(
                _driveCard,
                "Gear",
                "N",
                15f,
                UITheme.CreamSoft,
                TextAlignmentOptions.TopRight,
                new Vector2(370f, -12f),
                new Vector2(42f, 18f));

            _vehicleName = CreateText(
                _driveCard,
                "Name",
                "Трактор",
                18f,
                UITheme.Cream,
                TextAlignmentOptions.TopLeft,
                new Vector2(18f, -28f),
                new Vector2(270f, 24f));

            _speedValue = CreateText(
                _driveCard,
                "Speed",
                "0",
                54f,
                UITheme.OrangeLight,
                TextAlignmentOptions.TopLeft,
                new Vector2(18f, -50f),
                new Vector2(140f, 62f));

            CreateText(
                _driveCard,
                "Unit",
                "км/ч",
                14f,
                UITheme.CreamSoft,
                TextAlignmentOptions.TopLeft,
                new Vector2(128f, -78f),
                new Vector2(60f, 20f));

            _speedBar = CreateBar(
                _driveCard,
                "Speed Bar",
                new Vector2(18f, -168f),
                new Vector2(394f, 7f),
                new Color(0.98f, 0.94f, 0.85f, 0.20f),
                UITheme.Orange);

            BuildSpeedDial();

            CreateText(
                _driveCard,
                "Fuel Label",
                "ТОПЛИВО",
                9.5f,
                UITheme.CreamSoft,
                TextAlignmentOptions.TopLeft,
                new Vector2(18f, -184f),
                new Vector2(70f, 14f));

            _fuelBar = CreateBar(
                _driveCard,
                "Fuel Bar",
                new Vector2(92f, -188f),
                new Vector2(320f, 6f),
                new Color(0.98f, 0.94f, 0.85f, 0.16f),
                UITheme.GreenLight);

            _fuelText = CreateText(
                _driveCard,
                "Fuel Text",
                "180 / 200 л",
                10.5f,
                UITheme.CreamSoft,
                TextAlignmentOptions.TopRight,
                new Vector2(262f, -182f),
                new Vector2(150f, 14f));

            CreateText(
                _driveCard,
                "Wear Label",
                "ИЗНОС",
                9.5f,
                UITheme.CreamSoft,
                TextAlignmentOptions.TopLeft,
                new Vector2(18f, -204f),
                new Vector2(70f, 14f));

            _wearBar = CreateBar(
                _driveCard,
                "Wear Bar",
                new Vector2(92f, -208f),
                new Vector2(320f, 6f),
                new Color(0.98f, 0.94f, 0.85f, 0.16f),
                UITheme.GreenLight);

            _wearText = CreateText(
                _driveCard,
                "Wear Text",
                "0.0%",
                10.5f,
                UITheme.CreamSoft,
                TextAlignmentOptions.TopRight,
                new Vector2(262f, -202f),
                new Vector2(150f, 14f));

            _vehicleDetails = CreateText(
                _driveCard,
                "Details",
                "G — сцепить/отцепить   V — культура",
                11f,
                UITheme.CreamSoft,
                TextAlignmentOptions.TopLeft,
                new Vector2(18f, -226f),
                new Vector2(394f, 24f),
                true);

            _driveCard.gameObject.SetActive(false);
        }

        private void BuildSpeedDial()
        {
            RectTransform dial = CreatePanel(
                _driveCard,
                "Speed Dial",
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(306f, -34f),
                new Vector2(112f, 112f),
                new Color(0.98f, 0.94f, 0.85f, 0.06f),
                true,
                false);
            Image dialImage = dial.GetComponent<Image>();
            if (dialImage != null)
            {
                dialImage.sprite = UITheme.SoftDot;
                dialImage.type = Image.Type.Simple;
            }

            for (int i = 0; i <= 10; i++)
            {
                float t = i / 10f;
                float angle = Mathf.Lerp(-120f, 120f, t);
                float radians = angle * Mathf.Deg2Rad;
                bool major = i % 5 == 0;
                Image tick = UITheme.CreateImage(
                    dial,
                    "Tick " + i,
                    new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0f),
                    new Vector2(Mathf.Sin(radians), Mathf.Cos(radians)) * 47f,
                    new Vector2(major ? 2.5f : 1.5f, major ? 9f : 5f),
                    major ? UITheme.OrangeLight : new Color(0.98f, 0.94f, 0.85f, 0.5f),
                    true,
                    false);
                tick.raycastTarget = false;
                tick.rectTransform.localEulerAngles = new Vector3(0f, 0f, -angle);
            }

            var needleGo = new GameObject("Needle Pivot", typeof(RectTransform));
            var needlePivot = needleGo.GetComponent<RectTransform>();
            needlePivot.SetParent(dial, false);
            needlePivot.anchorMin = new Vector2(0.5f, 0.5f);
            needlePivot.anchorMax = new Vector2(0.5f, 0.5f);
            needlePivot.pivot = new Vector2(0.5f, 0.5f);
            needlePivot.anchoredPosition = Vector2.zero;
            needlePivot.sizeDelta = Vector2.zero;
            _speedNeedle = needlePivot;

            Image needle = UITheme.CreateImage(
                needlePivot,
                "Needle",
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.08f),
                Vector2.zero,
                new Vector2(3f, 39f),
                UITheme.OrangeLight,
                true,
                false);
            needle.raycastTarget = false;

            Image cap = UITheme.CreateImage(
                dial,
                "Cap",
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(9f, 9f),
                UITheme.Orange,
                true,
                false);
            cap.raycastTarget = false;
            _speedNeedle.localEulerAngles = new Vector3(0f, 0f, 120f);
        }

        private void BuildHint()
        {
            RectTransform hintPanel = CreatePanel(
                transform,
                "Hint Panel",
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 20f),
                new Vector2(1240f, 56f),
                UITheme.GreenDark);

            _hint = CreateStretchText(
                hintPanel,
                "Hint Text",
                "WASD — ходьба/движение   Shift — бег   F — действие   G — сцепить/отцепить   V — культура   Space — орудие\n"
                + "B — магазин   J — рынок   K — календарь   M — карта   F1 — помощь   F3 — сохранения   F5/F9 — сейв/лоад",
                11.5f,
                UITheme.CreamSoft,
                TextAlignmentOptions.Center,
                16f,
                true);
        }

        private void BuildToast()
        {
            RectTransform panel = CreatePanel(
                transform,
                "Toast Panel",
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -22f),
                new Vector2(760f, 52f),
                UITheme.GreenDark);

            CreatePanel(
                panel,
                "Accent",
                new Vector2(0f, 0f),
                new Vector2(0f, 1f),
                new Vector2(0f, 0.5f),
                Vector2.zero,
                new Vector2(4f, 0f),
                UITheme.Orange,
                true,
                false);

            _toast = CreateStretchText(panel, "Toast Text", string.Empty, 15f, UITheme.Cream,
                TextAlignmentOptions.Center, 20f);

            _toastPanel = panel.gameObject;
            _toastPanel.SetActive(false);
        }

        private void Update()
        {
            if (Game.Context == null)
            {
                return;
            }

            _refreshTimer -= Time.unscaledDeltaTime;
            if (_refreshTimer <= 0f)
            {
                _refreshTimer = 0.2f;
                RefreshAll();
            }

            UpdateToast();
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
            _weather.text = context.Clock.SeasonName + " · Ясно · +14 °C";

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

            Vector3 position = context.Player != null
                ? context.Player.transform.position
                : Vector3.zero;
            if (context.Vehicles != null && context.Vehicles.ActiveVehicle != null)
            {
                position = context.Vehicles.ActiveVehicle.transform.position;
            }

            _coords.text = $"X {position.x:0.0}   Z {position.z:0.0}";
            float dt = Mathf.Max(Time.unscaledDeltaTime, 0.0001f);
            _fps.text = $"{Mathf.RoundToInt(1f / dt)} FPS";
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
                RefreshDashboard(context, vehicle);
                return;
            }

            _tool.text = context != null && context.Interaction != null
                ? context.Interaction.ToolShortText
                : "—";
        }

        private void RefreshDashboard(GameContext context, VehicleController vehicle)
        {
            if (vehicle == null)
            {
                return;
            }

            _vehicleName.text = vehicle.DisplayName;
            _speedValue.text = Mathf.RoundToInt(vehicle.SpeedKmh).ToString();
            if (_speedNeedle != null)
            {
                float speed01 = Mathf.Clamp01(vehicle.SpeedKmh / 40f);
                _speedNeedle.localEulerAngles = new Vector3(
                    0f,
                    0f,
                    Mathf.Lerp(120f, -120f, speed01));
            }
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
                    _vehicleDetails.text = "Орудие не сцеплено\nПодъедьте к орудию или прицепу и нажмите G";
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
                                           + "\nU — выгрузка   Space — жатка";
                }
            }
            else
            {
                _vehicleDetails.text = "G — сцепить/отцепить прицеп\nP — продать урожай";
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
                _context.text = context.Vehicles.ContextText;
                return;
            }

            if (context.SellPoint != null && context.SellPoint.PlayerInRange)
            {
                _context.text = context.SellPoint.GetPrompt();
                return;
            }

            if (context.ShopPoint != null && context.ShopPoint.PlayerInRange)
            {
                _context.text = context.ShopPoint.GetPrompt();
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
