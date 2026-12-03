using System;
using Farm3D.Core;
using UnityEngine;

namespace Farm3D.Vehicles
{
    /// <summary>
    /// Interface implemented by anything a vehicle can pull or operate:
    /// a tractor implement or the combine header.
    /// </summary>
    public interface IVehicleWorker
    {
        bool IsWorking { get; }
        bool Lowered { get; }
        string WorkLabel { get; }

        void SetLowered(bool lowered);
        void Tick(float deltaTime, float speedMps);
    }

    /// <summary>
    /// Arcade vehicle motion. The prototype uses a deterministic kinematic
    /// model instead of WheelColliders: it is stable on the flat low-poly
    /// ground, easy to tune and works in batchmode smoke tests.
    /// </summary>
    public sealed class VehicleController : MonoBehaviour
    {
        public const int VehicleLayer = 9;

        private float _maxForward = 11f;
        private float _maxReverse = 4.5f;
        private float _acceleration = 6.5f;
        private float _braking = 16f;
        private float _turnRate = 58f;
        private float _speed;
        private float _yaw;
        private float _lastBlockedToast;
        private bool _working;
        private static readonly RaycastHit[] HitBuffer = new RaycastHit[32];

        public string DisplayName { get; private set; } = "Техника";
        public float FuelCapacityL { get; private set; } = 200f;
        public float FuelL { get; private set; }
        public float WearPercent { get; private set; }
        public float SpeedMps => _speed;
        public float SpeedKmh => Mathf.Abs(_speed) * 3.6f;
        public float SteerInput { get; private set; }
        public bool IsMoving => Mathf.Abs(_speed) > 0.15f;
        public bool IsDriverActive { get; private set; }
        public IVehicleWorker Worker { get; set; }

        public event Action<string> OnBlocked;
        public event Action OnFuelEmpty;

        public void Initialize(
            string displayName,
            float maxForward,
            float maxReverse,
            float acceleration,
            float turnRate,
            float fuelCapacityL,
            float fuelL,
            int layer = VehicleLayer)
        {
            DisplayName = displayName;
            _maxForward = Mathf.Max(1f, maxForward);
            _maxReverse = Mathf.Max(1f, maxReverse);
            _acceleration = Mathf.Max(0.5f, acceleration);
            _turnRate = Mathf.Max(5f, turnRate);
            FuelCapacityL = Mathf.Max(1f, fuelCapacityL);
            FuelL = Mathf.Clamp(fuelL, 0f, FuelCapacityL);
            gameObject.layer = layer;
        }

        public void SetDriverActive(bool active)
        {
            IsDriverActive = active;
            if (!active)
            {
                _speed = 0f;
                SteerInput = 0f;
            }
        }

        /// <summary>
        /// Advances the vehicle by one deterministic step. Called from Update
        /// while playing and directly from the batchmode smoke test.
        /// </summary>
        public void Tick(float deltaTime, float throttle, float steer)
        {
            float dt = Mathf.Clamp(deltaTime, 0f, 0.1f);
            if (dt <= 0f)
            {
                return;
            }

            bool hasFuel = FuelL > 0f;
            float power = hasFuel ? Mathf.Lerp(1f, 0.55f, Mathf.Clamp01(WearPercent / 100f)) : 0f;
            throttle = Mathf.Clamp(throttle, -1f, 1f);
            steer = Mathf.Clamp(steer, -1f, 1f);
            SteerInput = steer;

            if (!hasFuel)
            {
                throttle = 0f;
            }

            float targetSpeed = throttle >= 0f
                ? throttle * _maxForward * power
                : throttle * _maxReverse * power;

            float rate;
            if (Mathf.Abs(targetSpeed) < 0.01f)
            {
                rate = _braking * 0.45f;
            }
            else if (Mathf.Sign(targetSpeed) != Mathf.Sign(_speed) && Mathf.Abs(_speed) > 0.15f)
            {
                rate = _braking;
            }
            else
            {
                rate = _acceleration;
            }

            _speed = Mathf.MoveTowards(_speed, targetSpeed, rate * dt);

            if (Mathf.Abs(_speed) > 0.05f)
            {
                float speedFactor = Mathf.Clamp01(Mathf.Abs(_speed) / 4f);
                float reverseSign = _speed >= 0f ? 1f : -1f;
                _yaw += steer * _turnRate * (0.35f + 0.65f * speedFactor) * reverseSign * dt;
                _yaw = Mathf.Repeat(_yaw, 360f);
            }

            Quaternion rotation = Quaternion.Euler(0f, _yaw, 0f);
            transform.rotation = rotation;

            float step = Mathf.Abs(_speed) * dt;
            if (step > 0.0001f)
            {
                // Collision check must follow the actual travel direction, so it
                // also covers reversing (backwards) movement.
                Vector3 forward = rotation * Vector3.forward;
                Vector3 direction = _speed < 0f ? -forward : forward;

                if (IsBlocked(direction, step))
                {
                    _speed = 0f;
                }
                else
                {
                    transform.position += forward * _speed * dt;
                }
            }

            if (hasFuel)
            {
                float load = 0.006f + Mathf.Abs(throttle) * 0.085f;
                if (_working)
                {
                    load += 0.025f;
                }

                FuelL = Mathf.Max(0f, FuelL - load * dt);

                float distanceWear = Mathf.Abs(_speed) * dt * 0.006f;
                float workWear = _working ? dt * 0.045f : 0f;
                WearPercent = Mathf.Clamp(WearPercent + distanceWear + workWear, 0f, 100f);

                if (FuelL <= 0f)
                {
                    OnFuelEmpty?.Invoke();
                }
            }

            if (Worker != null)
            {
                Worker.Tick(dt, _speed);
                _working = Worker.IsWorking;
            }
            else
            {
                _working = false;
            }
        }

        private bool IsBlocked(Vector3 direction, float step)
        {
            Vector3 origin = transform.position + Vector3.up * 0.9f;
            Vector3 halfExtents = new Vector3(0.72f, 0.55f, 1.05f);
            Quaternion orientation = Quaternion.Euler(0f, _yaw, 0f);

            // A single cast covers world geometry, other vehicles, free trailers
            // and free implements. Colliders belonging to this vehicle (including
            // a hitched trailer/implement) are ignored, so attachments never
            // block their own tractor.
            int count = Physics.BoxCastNonAlloc(
                origin,
                halfExtents,
                direction,
                HitBuffer,
                orientation,
                step + 0.2f,
                ~0,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                Collider hit = HitBuffer[i].collider;
                if (hit == null)
                {
                    continue;
                }

                Transform hitTransform = hit.transform;
                if (hitTransform == transform || hitTransform.IsChildOf(transform))
                {
                    continue;
                }

                if (Time.unscaledTime - _lastBlockedToast > 2f)
                {
                    _lastBlockedToast = Time.unscaledTime;
                    OnBlocked?.Invoke("Путь перекрыт.");
                }

                return true;
            }

            return false;
        }

        public void Teleport(Vector3 position, float yaw)
        {
            _yaw = yaw;
            _speed = 0f;
            transform.position = new Vector3(position.x, 0.05f, position.z);
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
        }

        public void Refuel()
        {
            FuelL = FuelCapacityL;
        }

        public void Repair()
        {
            WearPercent = 0f;
        }

        public void RestoreState(float fuelL, float wearPercent)
        {
            FuelL = Mathf.Clamp(fuelL, 0f, FuelCapacityL);
            WearPercent = Mathf.Clamp(wearPercent, 0f, 100f);
            _speed = 0f;
        }

        public int GetServiceCost(float fuelPricePerLiter, int repairCostPerPercent)
        {
            float missingFuel = Mathf.Max(0f, FuelCapacityL - FuelL);
            return Mathf.CeilToInt(
                missingFuel * Mathf.Max(0f, fuelPricePerLiter)
                + WearPercent * Mathf.Max(0, repairCostPerPercent));
        }

        public bool NeedsService => FuelL < FuelCapacityL - 0.01f || WearPercent > 0.01f;

        public string FuelText => $"{Format.Number(Mathf.RoundToInt(FuelL))} / "
                                  + $"{Format.Number(Mathf.RoundToInt(FuelCapacityL))} л";

        public string WearText => Format.Decimal(WearPercent, 1) + "%";
    }
}
