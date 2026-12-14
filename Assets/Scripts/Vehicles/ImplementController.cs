using System.Collections.Generic;
using System.Text;
using Farm3D.Core;
using Farm3D.Economy;
using Farm3D.Fields;
using Farm3D.UI;
using UnityEngine;

namespace Farm3D.Vehicles
{
    /// <summary>
    /// One tractor implement (plow, seeder or fertilizer spreader). The model
    /// stays attached to the tractor hitch and processes field cells in a
    /// rectangle defined by its working width while lowered. Hitching slides
    /// the implement onto the drawbar over a short eased interval instead of
    /// teleporting it behind the tractor.
    /// </summary>
    public sealed class ImplementController : MonoBehaviour, IVehicleWorker
    {
        // Docking window: only a genuine hitch approach is animated, a far
        // jump (teleport, scripted test) is still placed instantly.
        private const float DockReachM = 6f;
        private const float DockDuration = 0.35f;
        private const float DockSnapM = 0.03f;

        private GameConfig _config;
        private CropDatabase _crops;
        private Wallet _wallet;
        private HUD _hud;
        private FieldManager _fields;
        private Transform _vehiclesRoot;
        private VehicleController _tractor;
        private System.Func<CropDefinition> _cropProvider;
        private readonly HashSet<int> _touched = new HashSet<int>();
        private readonly List<int> _changed = new List<int>(32);
        private FieldGrid _grid;
        private float _lastToastTime;
        private readonly Vector3 _hitchLocal = new Vector3(0f, 0.02f, -1.35f);
        private float _yawVelocity;
        private Vector3 _dockStart;
        private float _dockStartYaw;
        private float _dockTime;
        private bool _docking;
        private BoxCollider _hull;

        public string DisplayName { get; private set; } = "Орудие";
        public FieldOperation Operation { get; private set; }
        public float WorkingWidth { get; private set; } = 3f;
        public float WorkOffset { get; private set; } = 1.3f;
        public bool Lowered { get; private set; }
        public bool IsWorking { get; private set; }
        public bool IsAttached => _tractor != null;
        public VehicleController Tractor => _tractor;
        public BoxCollider Hull => _hull;
        public int AppliedTotal { get; private set; }
        public string WorkLabel => DisplayName + " " + Format.Decimal(WorkingWidth, 1) + " м";

        private void Awake()
        {
            _hull = GetComponent<BoxCollider>();
        }

        public void Initialize(
            Transform vehiclesRoot,
            string displayName,
            FieldOperation operation,
            float workingWidth,
            float workOffset,
            GameConfig config,
            CropDatabase crops,
            Wallet wallet,
            HUD hud,
            FieldManager fields,
            System.Func<CropDefinition> cropProvider)
        {
            _vehiclesRoot = vehiclesRoot;
            DisplayName = displayName;
            Operation = operation;
            WorkingWidth = Mathf.Max(0.5f, workingWidth);
            WorkOffset = Mathf.Max(0f, workOffset);
            _config = config;
            _crops = crops;
            _wallet = wallet;
            _hud = hud;
            _fields = fields;
            _cropProvider = cropProvider;
        }

        public void AttachTo(VehicleController tractor)
        {
            if (tractor == null)
            {
                return;
            }

            if (_tractor != null && _tractor != tractor)
            {
                _tractor.UnregisterSweepProbe(_hull);
            }

            if (_hull == null)
            {
                _hull = GetComponent<BoxCollider>();
            }

            _tractor = tractor;
            _yawVelocity = 0f;
            if (_vehiclesRoot != null)
            {
                transform.SetParent(_vehiclesRoot, true);
            }

            Vector3 gap = HitchPoint - transform.position;
            gap.y = 0f;
            _docking = gap.magnitude > DockSnapM && gap.magnitude <= DockReachM;

            if (_docking)
            {
                _dockStart = transform.position;
                _dockStartYaw = transform.eulerAngles.y;
                _dockTime = 0f;
            }
            else
            {
                transform.position = HitchPoint;
                transform.rotation = Quaternion.Euler(0f, tractor.transform.eulerAngles.y, 0f);
            }

            _tractor.RegisterSweepProbe(_hull);
            Physics.SyncTransforms();
        }

        public void Detach()
        {
            if (_tractor == null)
            {
                return;
            }

            VehicleController tractor = _tractor;
            tractor.UnregisterSweepProbe(_hull);
            tractor.IgnoreSweepCollider(_hull);
            SetLowered(false);
            _tractor = null;
            _yawVelocity = 0f;
            _docking = false;
            _dockTime = 0f;
            if (_vehiclesRoot != null)
            {
                transform.SetParent(_vehiclesRoot, true);
            }
            else
            {
                transform.SetParent(null, true);
            }
        }

        private void OnDestroy()
        {
            if (_tractor != null)
            {
                _tractor.UnregisterSweepProbe(_hull);
            }
        }

        public Vector3 HitchPoint => _tractor != null
            ? _tractor.transform.TransformPoint(_hitchLocal)
            : transform.position;

        /// <summary>
        /// Implements are rigidly mounted, so the yaw spring is much stiffer
        /// than the trailer's but still avoids a hard parent snap. The yaw
        /// sweep matters here too: a wide implement turning next to a fence
        /// can otherwise rotate a wing straight through it.
        /// </summary>
        public void FollowTick(float deltaTime)
        {
            if (_tractor == null)
            {
                return;
            }

            float dt = Mathf.Clamp(deltaTime, 0f, 0.1f);
            Vector3 previousPosition = transform.position;
            Quaternion previousRotation = transform.rotation;
            Vector3 hitch = HitchPoint;
            float currentYaw = transform.eulerAngles.y;
            float targetYaw = _tractor.transform.eulerAngles.y;

            if (_docking)
            {
                _dockTime += dt;
                float t = Mathf.Clamp01(_dockTime / DockDuration);
                float eased = t * t * (3f - 2f * t);
                transform.position = Vector3.Lerp(_dockStart, hitch, eased);
                transform.rotation = Quaternion.Euler(
                    0f,
                    Mathf.LerpAngle(_dockStartYaw, targetYaw, eased),
                    0f);

                if (t >= 1f)
                {
                    _docking = false;
                    _yawVelocity = 0f;
                    transform.position = hitch;
                    transform.rotation = Quaternion.Euler(0f, targetYaw, 0f);
                }

                MachineCollision.ResolveOverlap(
                    _hull,
                    _tractor.transform,
                    null,
                    2);
                Physics.SyncTransforms();
                return;
            }

            if (dt <= 0f)
            {
                transform.position = hitch;
                return;
            }

            float error = Mathf.DeltaAngle(currentYaw, targetYaw);

            _yawVelocity += error * 140f * dt;
            _yawVelocity *= Mathf.Exp(-18f * dt);
            _yawVelocity = Mathf.Clamp(_yawVelocity, -360f, 360f);

            Quaternion desiredRotation = Quaternion.Euler(
                0f,
                currentYaw + _yawVelocity * dt,
                0f);

            if (!MachineCollision.SweepPose(
                    _hull,
                    previousPosition,
                    previousRotation,
                    hitch,
                    desiredRotation,
                    _tractor.transform,
                    null,
                    out Vector3 safePosition,
                    out Quaternion safeRotation,
                    out _))
            {
                Vector3 correction = safePosition - hitch;
                correction.y = 0f;
                _tractor.ApplyRigCorrection(correction);
                _yawVelocity = 0f;
                hitch = HitchPoint;
                desiredRotation = Quaternion.Euler(
                    0f,
                    safeRotation.eulerAngles.y,
                    0f);
            }

            transform.position = hitch;
            transform.rotation = desiredRotation;
            ResolveRigOverlap();
            Physics.SyncTransforms();
        }

        /// <summary>
        /// Pushes residual overlaps out of the implement and gives the same
        /// correction to the tractor, keeping the drawbar connected.
        /// </summary>
        private void ResolveRigOverlap()
        {
            if (_hull == null || !_hull.enabled || _tractor == null)
            {
                return;
            }

            for (int pass = 0; pass < 3; pass++)
            {
                Vector3 correction = MachineCollision.ResolveOverlap(
                    _hull,
                    _tractor.transform,
                    null,
                    1);
                if (correction.sqrMagnitude < 0.000001f)
                {
                    break;
                }

                _tractor.ApplyRigCorrection(correction);
                transform.position = HitchPoint;
                Physics.SyncTransforms();
            }
        }

        private void LateUpdate()
        {
            FollowTick(Time.deltaTime);
        }

        public void SetLowered(bool lowered)
        {
            if (Lowered == lowered)
            {
                return;
            }

            Lowered = lowered;
            IsWorking = false;
            _touched.Clear();
            _grid = null;

            if (lowered && _hud != null)
            {
                _hud.ShowToast(DisplayName + " опущено. Начните движение.");
            }
        }

        public void Tick(float deltaTime, float speedMps)
        {
            IsWorking = false;

            if (!Lowered || _tractor == null || _fields == null || _config == null)
            {
                return;
            }

            if (Mathf.Abs(speedMps) < 0.35f)
            {
                return;
            }

            Vector3 forward = _tractor.transform.forward;
            Vector3 center = transform.position - forward * WorkOffset;
            FieldGrid grid = _fields.GetAt(center);
            if (grid == null)
            {
                _grid = null;
                _touched.Clear();
                return;
            }

            if (!grid.IsOwned)
            {
                _grid = null;
                _touched.Clear();
                ToastThrottled("Поле не куплено: откройте «Финансы» (O) и купите участок.");
                return;
            }

            if (_grid != grid)
            {
                _grid = grid;
                _touched.Clear();
            }

            CropDefinition crop = Operation == FieldOperation.Sow && _cropProvider != null
                ? _cropProvider()
                : null;

            if (Operation == FieldOperation.Sow && crop == null)
            {
                ToastThrottled("Нет культуры для сеялки.");
                return;
            }

            float workLength = Mathf.Clamp(Mathf.Abs(speedMps) * Mathf.Max(0.01f, deltaTime) + 1.6f, 1.6f, 4f);
            float costPerCell = GetCostPerCell(crop);
            int estimatedCells = Mathf.CeilToInt(
                (WorkingWidth / grid.CellSize + 1f) * (workLength / grid.CellSize + 1f));

            if (costPerCell > 0f && _wallet != null
                && !_wallet.CanAfford(Mathf.CeilToInt(costPerCell * estimatedCells)))
            {
                SetLowered(false);
                ToastThrottled("Недостаточно денег на семена или удобрение.");
                return;
            }

            _changed.Clear();
            int applied = grid.ApplyFootprint(
                Operation,
                center,
                forward,
                WorkingWidth,
                workLength,
                crop != null ? crop.Id : null,
                out _,
                _touched,
                _changed);

            if (applied <= 0)
            {
                return;
            }

            for (int i = 0; i < _changed.Count; i++)
            {
                _touched.Add(_changed[i]);
            }

            int cost = Mathf.CeilToInt(applied * costPerCell);
            if (cost > 0)
            {
                _wallet?.Spend(cost);
                Game.Context?.Finance?.Expense(
                    Operation == FieldOperation.Sow
                        ? FinanceCategory.Seeds
                        : FinanceCategory.Fertilizer,
                    cost);
            }

            AppliedTotal += applied;
            IsWorking = true;
        }

        private float GetCostPerCell(CropDefinition crop)
        {
            switch (Operation)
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

        public string Describe()
        {
            var builder = new StringBuilder();
            builder.Append(WorkLabel);
            builder.Append(" · ");
            builder.Append(Lowered ? "опущено" : "поднято");

            if (Operation == FieldOperation.Sow && _cropProvider != null)
            {
                CropDefinition crop = _cropProvider();
                builder.Append(" · ");
                builder.Append(crop != null ? crop.DisplayName : "нет культуры");
            }

            builder.Append(" · клеток: ");
            builder.Append(AppliedTotal);
            return builder.ToString();
        }

        private void ToastThrottled(string message)
        {
            if (Time.unscaledTime - _lastToastTime < 1.5f)
            {
                return;
            }

            _lastToastTime = Time.unscaledTime;
            _hud?.ShowToast(message);
        }
    }
}
