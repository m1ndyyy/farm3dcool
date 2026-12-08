using System.Collections.Generic;
using System.Text;
using Farm3D.Core;
using Farm3D.Economy;
using Farm3D.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;

namespace Farm3D.Fields
{
    /// <summary>
    /// Mouse-driven Stage 2 field work. The player selects a tool with 1-4,
    /// paints a square brush over a field and pays for seeds and fertilizer.
    /// Hand tools only reach the ground the farmer is actually standing on,
    /// so the brush has to sit within arm's length of the player.
    /// </summary>
    public sealed class FieldInteraction : MonoBehaviour
    {
        private static readonly Color ValidColor = new Color(0.30f, 0.95f, 0.40f, 0.28f);
        private static readonly Color InvalidColor = new Color(0.95f, 0.30f, 0.20f, 0.28f);

        // Hand reach: with a 2 m grid this is barely more than the cell the
        // farmer stands next to, so manual work really means "right here".
        private const float ReachMeters = 2.2f;

        private GameConfig _config;
        private GameClock _clock;
        private CropDatabase _crops;
        private Wallet _wallet;
        private CargoHold _cargo;
        private Camera _camera;
        private HUD _hud;
        private Transform _player;
        private bool _outOfReach;

        private GameObject _preview;
        private Material _previewMaterial;
        private FieldTool _tool = FieldTool.Plow;
        private int _cropIndex;
        private FieldGrid _hoverGrid;
        private int _hoverX = -1;
        private int _hoverZ = -1;
        private FieldGrid _strokeGrid;
        private readonly HashSet<int> _strokeTouched = new HashSet<int>();
        private readonly List<int> _changed = new List<int>(32);
        private int _strokeApplied;
        private int _strokeCost;
        private float _strokeHarvested;
        private float _lastToastTime;

        public FieldTool Tool => _tool;
        public int SelectedCropIndex => _cropIndex;
        public string HoverText { get; private set; } = "Наведите курсор на поле";

        public void SetSelectedCropIndex(int index)
        {
            if (_crops != null && _crops.Count > 0)
            {
                _cropIndex = Mathf.Clamp(index, 0, _crops.Count - 1);
            }
        }

        public CropDefinition SelectedCrop
        {
            get
            {
                if (_crops == null || _crops.Count == 0)
                {
                    return null;
                }

                _cropIndex = Mathf.Clamp(_cropIndex, 0, _crops.Count - 1);
                return _crops.Crops[_cropIndex];
            }
        }

        public string ToolText
        {
            get
            {
                var builder = new StringBuilder();
                CropDefinition crop = SelectedCrop;
                int width = CurrentRadius * 2 + 1;

                builder.AppendLine("ИНСТРУМЕНТ");
                builder.Append("<color=#F2C63D>");
                builder.Append(FieldToolInfo.Name(_tool));
                builder.AppendLine("</color>");
                builder.Append("Кисть: ");
                builder.Append(width * Mathf.RoundToInt(_config != null ? _config.CellSizeMeters : 2f));
                builder.AppendLine(" × " + width * Mathf.RoundToInt(_config != null ? _config.CellSizeMeters : 2f) + " м");
                builder.AppendLine();
                builder.Append("Культура: <b>");
                builder.Append(crop != null ? crop.DisplayName : "—");
                builder.AppendLine("</b>  (R)");

                if (crop != null)
                {
                    builder.AppendLine(Format.PricePer1000L(crop.PricePer1000L));
                    builder.Append("Урожай: ");
                    builder.Append(Format.Number(Mathf.RoundToInt(crop.YieldLPerHa)));
                    builder.AppendLine(" л/га");
                    builder.Append("Сев: ");
                    builder.Append(Format.Number(Mathf.RoundToInt(crop.SeedLPerHa)));
                    builder.AppendLine(" л/га");
                }

                builder.AppendLine();
                builder.Append(CostLine());
                return builder.ToString();
            }
        }

        /// <summary>Two compact lines for the HUD tool card.</summary>
        public string ToolShortText
        {
            get
            {
                CropDefinition crop = SelectedCrop;
                int width = CurrentRadius * 2 + 1;
                int brush = width * Mathf.RoundToInt(_config != null ? _config.CellSizeMeters : 2f);
                return FieldToolInfo.Name(_tool)
                       + "\n"
                       + brush
                       + " × "
                       + brush
                       + " м · "
                       + (crop != null ? crop.DisplayName : "—");
            }
        }

        public static FieldInteraction Create(
            Transform parent,
            GameConfig config,
            GameClock clock,
            CropDatabase crops,
            Wallet wallet,
            CargoHold cargo,
            Camera camera,
            HUD hud,
            Transform player)
        {
            var go = new GameObject("Field Interaction");
            go.transform.SetParent(parent, false);

            var interaction = go.AddComponent<FieldInteraction>();
            interaction.Initialize(config, clock, crops, wallet, cargo, camera, hud, player);
            return interaction;
        }

        private void Initialize(
            GameConfig config,
            GameClock clock,
            CropDatabase crops,
            Wallet wallet,
            CargoHold cargo,
            Camera camera,
            HUD hud,
            Transform player)
        {
            _config = config;
            _clock = clock;
            _crops = crops;
            _wallet = wallet;
            _cargo = cargo;
            _camera = camera;
            _hud = hud;
            _player = player;

            CreatePreview();
        }

        private void CreatePreview()
        {
            _preview = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _preview.name = "Brush Preview";
            _preview.transform.SetParent(transform, false);
            RuntimeUtility.Destroy(_preview.GetComponent<Collider>());

            var renderer = _preview.GetComponent<Renderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            _previewMaterial = CreatePreviewMaterial();
            renderer.sharedMaterial = _previewMaterial;
            _preview.SetActive(false);
        }

        private static Material CreatePreviewMaterial()
        {
            var material = new Material(Shader.Find("Standard"))
            {
                name = "Brush Preview",
                color = ValidColor
            };

            material.SetFloat("_Mode", 3f);
            material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.DisableKeyword("_ALPHATEST_ON");
            material.EnableKeyword("_ALPHABLEND_ON");
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            material.renderQueue = 3000;

            if (material.HasProperty("_Glossiness"))
            {
                material.SetFloat("_Glossiness", 0f);
            }

            if (material.HasProperty("_Metallic"))
            {
                material.SetFloat("_Metallic", 0f);
            }

            return material;
        }

        private void Update()
        {
            if (_config == null || _camera == null || UIManager.IsModalOpen)
            {
                return;
            }

            HandleHotkeys();

            bool overUI = EventSystem.current != null
                          && EventSystem.current.IsPointerOverGameObject();
            bool hasCell = TryGetCell(overUI, out FieldGrid grid, out int cellX, out int cellZ);

            _hoverGrid = hasCell ? grid : null;
            _hoverX = cellX;
            _hoverZ = cellZ;
            _outOfReach = hasCell && !InReach(grid, cellX, cellZ);
            UpdateHoverText();
            UpdatePreview();

            if (Input.GetMouseButtonDown(0))
            {
                BeginStroke();
            }

            if (hasCell && !overUI && !_outOfReach && Input.GetMouseButton(0))
            {
                ApplyBrush(grid, cellX, cellZ);
            }

            if (hasCell && !overUI && _outOfReach && Input.GetMouseButtonDown(0))
            {
                ToastThrottled("Слишком далеко: подойдите вплотную к месту работы.");
            }

            if (Input.GetMouseButtonUp(0))
            {
                FinishStroke();
            }
        }

        /// <summary>
        /// Hand tools only work within arm's length of the farmer, so the
        /// brush has to be essentially under his feet. Without a player the
        /// check stays open, which keeps scripted editor checks working.
        /// </summary>
        private bool InReach(FieldGrid grid, int cellX, int cellZ)
        {
            if (_player == null || grid == null)
            {
                return true;
            }

            Vector3 target = grid.CellCenter(cellX, cellZ);
            Vector3 delta = target - _player.position;
            delta.y = 0f;
            return delta.magnitude <= ReachMeters;
        }

        private void HandleHotkeys()
        {
            if (Input.GetKeyDown(KeyCode.Alpha1))
            {
                SetTool(FieldTool.Plow);
            }
            else if (Input.GetKeyDown(KeyCode.Alpha2))
            {
                SetTool(FieldTool.Sow);
            }
            else if (Input.GetKeyDown(KeyCode.Alpha3))
            {
                SetTool(FieldTool.Fertilize);
            }
            else if (Input.GetKeyDown(KeyCode.Alpha4))
            {
                SetTool(FieldTool.Harvest);
            }

            if (Input.GetKeyDown(KeyCode.R))
            {
                CycleCrop();
            }

            if (Input.GetKeyDown(KeyCode.T))
            {
                _clock.AdvanceHours(1);
                ShowToast("Время: +1 час");
            }

            if (Input.GetKeyDown(KeyCode.Y))
            {
                _clock.AdvanceHours(24);
                ShowToast("Время: +1 день");
            }
        }

        private void SetTool(FieldTool tool)
        {
            if (_tool == tool)
            {
                return;
            }

            _tool = tool;
            ClearStroke();
            ShowToast("Инструмент: " + FieldToolInfo.Name(tool));
        }

        private void CycleCrop()
        {
            if (_crops == null || _crops.Count == 0)
            {
                ShowToast("Нет загруженных культур.");
                return;
            }

            _cropIndex = (_cropIndex + 1) % _crops.Count;
            ClearStroke();
            ShowToast("Культура: " + SelectedCrop.DisplayName);
        }

        private bool TryGetCell(bool overUI, out FieldGrid grid, out int cellX, out int cellZ)
        {
            grid = null;
            cellX = -1;
            cellZ = -1;

            if (overUI)
            {
                return false;
            }

            Ray ray = _camera.ScreenPointToRay(Input.mousePosition);
            if (!Physics.Raycast(
                    ray,
                    out RaycastHit hit,
                    500f,
                    1 << FieldView.Layer,
                    QueryTriggerInteraction.Ignore))
            {
                return false;
            }

            var view = hit.collider.GetComponent<FieldView>();
            if (view == null || view.Grid == null)
            {
                return false;
            }

            if (!view.Grid.WorldToCell(hit.point, out cellX, out cellZ))
            {
                return false;
            }

            grid = view.Grid;
            return true;
        }

        private void UpdateHoverText()
        {
            if (_hoverGrid == null)
            {
                HoverText = "Наведите курсор на поле";
                return;
            }

            if (!_hoverGrid.IsOwned)
            {
                HoverText = _hoverGrid.DisplayName
                            + " · земля не куплена"
                            + "\nКупите участок в разделе «Финансы» (O)";
                return;
            }

            HoverText = _hoverGrid.DisplayName
                        + " · клетка " + (_hoverX + 1) + "," + (_hoverZ + 1)
                        + "\n" + _hoverGrid.GetCellStateText(_hoverX, _hoverZ)
                        + (_outOfReach ? "\n<color=#E8806A>Слишком далеко — подойдите вплотную</color>"
                                       : string.Empty);
        }

        private void UpdatePreview()
        {
            if (_hoverGrid == null)
            {
                _preview.SetActive(false);
                return;
            }

            int radius = CurrentRadius;
            int width = radius * 2 + 1;
            Vector3 center = _hoverGrid.CellCenter(_hoverX, _hoverZ);

            _preview.transform.position = new Vector3(center.x, 0.08f, center.z);
            _preview.transform.localScale = new Vector3(
                width * _hoverGrid.CellSize,
                0.01f,
                width * _hoverGrid.CellSize);

            bool valid = _hoverGrid.IsOwned
                         && !_outOfReach
                         && _hoverGrid.HasValidInBrush(
                             FieldToolInfo.ToOperation(_tool),
                             _hoverX,
                             _hoverZ,
                             radius,
                             _strokeTouched);

            _previewMaterial.color = valid ? ValidColor : InvalidColor;
            _preview.SetActive(true);
        }

        private void BeginStroke()
        {
            _strokeGrid = null;
            _strokeTouched.Clear();
            _strokeApplied = 0;
            _strokeCost = 0;
            _strokeHarvested = 0f;
        }

        private void FinishStroke()
        {
            if (_strokeApplied > 0)
            {
                string message = FieldToolInfo.PastTense(_tool) + ": " + _strokeApplied + " клеток";

                if (_strokeHarvested > 0f)
                {
                    message += " · " + Format.Liters(_strokeHarvested) + " в груз";
                }

                if (_strokeCost > 0)
                {
                    message += " · -" + Format.Money(_strokeCost);
                }

                ShowToast(message);
            }

            ClearStroke();
        }

        private void ClearStroke()
        {
            _strokeGrid = null;
            _strokeTouched.Clear();
            _strokeApplied = 0;
            _strokeCost = 0;
            _strokeHarvested = 0f;
        }

        private void ApplyBrush(FieldGrid grid, int centerX, int centerZ)
        {
            if (!grid.IsOwned)
            {
                ToastThrottled("Земля не куплена: откройте «Финансы» (O) и купите участок.");
                return;
            }

            if (_strokeGrid != grid)
            {
                _strokeGrid = grid;
                _strokeTouched.Clear();
                _strokeApplied = 0;
                _strokeCost = 0;
                _strokeHarvested = 0f;
            }

            FieldOperation operation = FieldToolInfo.ToOperation(_tool);
            CropDefinition crop = SelectedCrop;

            if (operation == FieldOperation.Sow && crop == null)
            {
                ToastThrottled("Нет культуры для посева.");
                return;
            }

            int radius = CurrentRadius;
            int brushCells = (radius * 2 + 1) * (radius * 2 + 1);
            float costPerCell = GetCostPerCell(operation, crop);
            int maxCost = Mathf.CeilToInt(costPerCell * brushCells);

            if (maxCost > 0 && _wallet != null && !_wallet.CanAfford(maxCost))
            {
                ToastThrottled("Недостаточно денег.");
                return;
            }

            _changed.Clear();
            int applied = grid.Apply(
                operation,
                centerX,
                centerZ,
                radius,
                crop != null ? crop.Id : null,
                out Dictionary<string, float> harvested,
                _strokeTouched,
                _changed);

            if (applied <= 0)
            {
                if (Input.GetMouseButtonDown(0))
                {
                    ToastThrottled("Инструмент здесь не подходит.");
                }

                return;
            }

            for (int i = 0; i < _changed.Count; i++)
            {
                _strokeTouched.Add(_changed[i]);
            }

            int cost = Mathf.CeilToInt(applied * costPerCell);
            if (cost > 0)
            {
                _wallet?.Spend(cost);
                Game.Context?.Finance?.Expense(
                    operation == FieldOperation.Sow
                        ? FinanceCategory.Seeds
                        : FinanceCategory.Fertilizer,
                    cost);
                _strokeCost += cost;
            }

            _strokeApplied += applied;

            if (harvested != null && _cargo != null)
            {
                foreach (KeyValuePair<string, float> pair in harvested)
                {
                    float accepted = _cargo.Add(pair.Key, pair.Value);
                    _strokeHarvested += accepted;

                    if (accepted + 0.01f < pair.Value)
                    {
                        ToastThrottled("Груз полон. Часть урожая потеряна.");
                    }
                }
            }
        }

        private int CurrentRadius =>
            _tool == FieldTool.Harvest
                ? _config.HarvestBrushRadiusCells
                : _config.BrushRadiusCells;

        private float GetCostPerCell(FieldOperation operation, CropDefinition crop)
        {
            switch (operation)
            {
                case FieldOperation.Sow:
                    return crop != null
                        ? crop.SeedPerCell(_config.CellSizeMeters)
                          * crop.PricePerLiter
                          * _config.SeedCostMultiplier
                        : 0f;

                case FieldOperation.Fertilize:
                    return _config.FertilizerCostPerCell;

                default:
                    return 0f;
            }
        }

        private string CostLine()
        {
            FieldOperation operation = FieldToolInfo.ToOperation(_tool);

            switch (operation)
            {
                case FieldOperation.Sow:
                    return "Семена: "
                           + Format.Decimal(GetCostPerCell(operation, SelectedCrop), 2)
                           + " руб./клетка · ЛКМ — сеять";

                case FieldOperation.Fertilize:
                    return "Удобрение: "
                           + Format.Decimal(GetCostPerCell(operation, SelectedCrop), 2)
                           + " руб./клетка · 2 прохода";

                case FieldOperation.Harvest:
                    return "Уборка → груз · ЛКМ — убирать";

                default:
                    return "Бесплатно · ЛКМ — пахать";
            }
        }

        private void ToastThrottled(string message)
        {
            if (Time.unscaledTime - _lastToastTime < 1.2f)
            {
                return;
            }

            _lastToastTime = Time.unscaledTime;
            ShowToast(message);
        }

        private void ShowToast(string message)
        {
            _hud?.ShowToast(message);
        }

        private void OnDisable()
        {
            if (_preview != null)
            {
                _preview.SetActive(false);
            }

            ClearStroke();
            _hoverGrid = null;
            HoverText = "Наведите курсор на поле";
        }

        private void OnDestroy()
        {
            RuntimeUtility.Destroy(_previewMaterial);
        }
    }
}
