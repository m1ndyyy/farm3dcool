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
    /// Combine harvester header and grain tank. The header harvests a 6 m
    /// strip, the 5 000 L tank is unloaded into a trailer with U.
    /// </summary>
    public sealed class CombineHarvester : MonoBehaviour, IVehicleWorker
    {
        private VehicleController _vehicle;
        private FieldManager _fields;
        private HUD _hud;
        private Transform _header;
        private float _depth;
        private GrainAuger _auger;
        private Vector3 _headerBasePosition;
        private readonly List<int> _changed = new List<int>(32);
        private float _lastToastTime;

        public CargoHold Tank { get; private set; }
        public bool Lowered { get; private set; }
        public bool IsWorking { get; private set; }
        public int AppliedTotal { get; private set; }
        public float WorkingWidth { get; private set; } = 6f;
        public float WorkOffset { get; private set; } = 2.9f;
        public string WorkLabel => "Жатка " + Format.Decimal(WorkingWidth, 1) + " м";

        public void Initialize(
            VehicleController vehicle,
            Transform header,
            FieldManager fields,
            HUD hud,
            float tankCapacityL = 5000f,
            float workingWidth = 6f,
            float workOffset = 2.9f)
        {
            _vehicle = vehicle;
            _header = header;
            _depth = header != null ? header.GetComponent<BoxCollider>()?.size.z ?? 2f : 2f;
            _fields = fields;
            _hud = hud;
            Tank = new CargoHold(tankCapacityL);
            Tank.OnAdded += previous =>
            {
                float threshold = Tank.CapacityL * .9f;
                if (previous >= threshold || Tank.TotalLiters < threshold) return;
                Game.Context?.Audio?.PlayTankWarning();
                _hud?.ShowToast("Бункер заполнен на 90% или больше. Подъедьте к прицепу и нажмите U.");
            };
            WorkingWidth = Mathf.Max(0.5f, workingWidth);
            WorkOffset = Mathf.Max(0f, workOffset);

            if (_header != null)
            {
                _headerBasePosition = _header.localPosition;
                SetLowered(false);
            }
        }

        public void SetLowered(bool lowered)
        {
            Lowered = lowered;
            IsWorking = false;

            if (_header != null)
            {
                _header.localPosition = _headerBasePosition
                                        + (lowered ? Vector3.zero : Vector3.up * 0.45f);
            }

            if (lowered)
            {
                _hud?.ShowToast("Жатка опущена. Начните движение.");
            }
        }

        public void Tick(float deltaTime, float speedMps)
        {
            IsWorking = false;

            if (!Lowered || _vehicle == null || _fields == null)
            {
                return;
            }

            if (Mathf.Abs(speedMps) < 0.35f)
            {
                return;
            }

            if (Tank.FreeLiters <= 0.5f)
            {
                ToastThrottled("Бункер полон. Выгрузите урожай в прицеп (U).");
                return;
            }

            Vector3 forward = _vehicle.transform.forward;
            // Sweep from the previous position up to the cutter, never ahead of it.
            float travel = speedMps * deltaTime;
            Vector3 center = transform.position + forward * (WorkOffset - travel * 0.5f);
            FieldGrid grid = _fields.GetAt(center);
            if (grid == null)
            {
                return;
            }

            if (!grid.IsOwned)
            {
                ToastThrottled("Поле не куплено: откройте «Финансы» (O) и купите участок.");
                return;
            }

            float workLength = _depth + Mathf.Abs(travel);
            _changed.Clear();

            int applied = grid.ApplyFootprint(
                FieldOperation.Harvest,
                center,
                forward,
                WorkingWidth,
                workLength,
                null,
                out Dictionary<string, float> harvested,
                null,
                _changed);

            if (applied <= 0 || harvested == null)
            {
                return;
            }

            bool lost = false;
            foreach (KeyValuePair<string, float> pair in harvested)
            {
                float accepted = Tank.Add(pair.Key, pair.Value);
                if (accepted + 0.01f < pair.Value)
                {
                    lost = true;
                }
            }

            AppliedTotal += applied;
            IsWorking = true;

            if (lost)
            {
                ToastThrottled("Бункер полон: U рядом с прицепом выгрузит его. Часть урожая потеряна.");
            }
        }

        public float UnloadTo(TrailerController trailer)
        {
            if (trailer == null || trailer.Cargo == null || Tank.TotalLiters <= 0f)
            {
                return 0f;
            }

            float moved = Tank.TransferTo(trailer.Cargo);
            if (moved > 0f)
            {
                // Swing the auger out towards the trailer and pour: the liters
                // move instantly, the animation just makes the transfer read.
                _auger?.BeginUnload(trailer.transform.position, moved);

                _hud?.ShowToast(
                    "Выгружено в прицеп: "
                    + Format.Liters(moved)
                    + " · в прицепе "
                    + Format.Liters(trailer.Cargo.TotalLiters)
                    + " / "
                    + Format.Liters(trailer.Cargo.CapacityL));
            }
            else
            {
                ToastThrottled("Прицеп полон.");
            }

            return moved;
        }

        /// <summary>
        /// Registers the unloading auger that is animated on transfer. Built by
        /// the vehicle manager after the model is known.
        /// </summary>
        public void SetAuger(GrainAuger auger)
        {
            _auger = auger;
        }

        public GrainAuger Auger => _auger;

        public string Describe()
        {
            var builder = new StringBuilder();
            builder.Append(WorkLabel);
            builder.Append(" · ");
            builder.Append(Lowered ? "опущена" : "поднята");
            builder.Append(" · бункер ");
            builder.Append(Format.Liters(Tank.TotalLiters));
            builder.Append(" / ");
            builder.Append(Format.Liters(Tank.CapacityL));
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
