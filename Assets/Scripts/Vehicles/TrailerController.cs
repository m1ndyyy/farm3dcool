using Farm3D.Economy;
using UnityEngine;

namespace Farm3D.Vehicles
{
    /// <summary>
    /// Grain trailer. The trailer is not parented to the tractor: its origin
    /// sits on the moving hitch point and its yaw follows with a spring, so it
    /// swings realistically behind the tractor instead of looking glued on.
    /// </summary>
    public sealed class TrailerController : MonoBehaviour
    {
        private Transform _vehiclesRoot;
        private readonly Vector3 _hitchLocal = new Vector3(0f, 0.02f, -1.35f);
        private float _yawVelocity;
        private float _measuredSpeedMps;
        private BoxCollider _hull;

        public CargoHold Cargo { get; private set; }
        public bool IsAttached { get; private set; }
        public VehicleController Tractor { get; private set; }
        public BoxCollider Hull => _hull;

        private void Awake()
        {
            _hull = GetComponent<BoxCollider>();
        }

        /// <summary>
        /// Signed speed measured from the trailer's own position change. The
        /// wheels use it, so they keep rolling when the trailer is pulled,
        /// pushed or nudged by another machine.
        /// </summary>
        public float MeasuredSpeedMps => _measuredSpeedMps;

        public Vector3 HitchPoint => Tractor != null
            ? Tractor.transform.TransformPoint(_hitchLocal)
            : transform.position;

        public void Initialize(Transform vehiclesRoot, float capacityLiters)
        {
            _vehiclesRoot = vehiclesRoot;
            Cargo = new CargoHold(capacityLiters);
        }

        public void AttachTo(VehicleController tractor)
        {
            if (tractor == null)
            {
                return;
            }

            if (Tractor != null && Tractor != tractor)
            {
                Tractor.UnregisterSweepProbe(_hull);
            }

            if (_hull == null)
            {
                _hull = GetComponent<BoxCollider>();
            }

            Tractor = tractor;
            IsAttached = true;
            _yawVelocity = 0f;
            _measuredSpeedMps = 0f;

            if (_vehiclesRoot != null)
            {
                transform.SetParent(_vehiclesRoot, true);
            }

            transform.position = HitchPoint;
            transform.rotation = Quaternion.Euler(0f, tractor.transform.eulerAngles.y, 0f);
            tractor.RegisterSweepProbe(_hull);
            Physics.SyncTransforms();
        }

        public void Detach()
        {
            if (!IsAttached)
            {
                return;
            }

            Tractor?.UnregisterSweepProbe(_hull);
            IsAttached = false;
            Tractor = null;
            _yawVelocity = 0f;
            _measuredSpeedMps = 0f;

            if (_vehiclesRoot != null)
            {
                transform.SetParent(_vehiclesRoot, true);
            }
        }

        private void OnDestroy()
        {
            if (Tractor != null)
            {
                Tractor.UnregisterSweepProbe(_hull);
            }
        }

        /// <summary>
        /// Keeps the hitch point glued to the tractor while the trailer yaw
        /// follows through a damped spring. Public for batchmode smoke tests.
        /// </summary>
        public void FollowTick(float deltaTime)
        {
            if (!IsAttached || Tractor == null)
            {
                return;
            }

            float dt = Mathf.Clamp(deltaTime, 0f, 0.1f);
            Vector3 previousPosition = transform.position;
            transform.position = HitchPoint;

            if (dt <= 0f)
            {
                return;
            }

            float currentYaw = transform.eulerAngles.y;
            float targetYaw = Tractor.transform.eulerAngles.y;
            float error = Mathf.DeltaAngle(currentYaw, targetYaw);

            _yawVelocity += error * 26f * dt;
            _yawVelocity *= Mathf.Exp(-6.5f * dt);
            _yawVelocity = Mathf.Clamp(_yawVelocity, -180f, 180f);

            transform.rotation = Quaternion.Euler(0f, currentYaw + _yawVelocity * dt, 0f);

            Vector3 motion = transform.position - previousPosition;
            motion.y = 0f;
            _measuredSpeedMps = Mathf.Clamp(
                Vector3.Dot(motion, transform.forward) / dt,
                -20f,
                20f);
        }

        private void LateUpdate()
        {
            FollowTick(Time.deltaTime);
        }

        public void Teleport(Vector3 position, float yaw)
        {
            if (IsAttached)
            {
                Detach();
            }

            transform.position = new Vector3(position.x, 0.05f, position.z);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            _measuredSpeedMps = 0f;
            GetComponent<MachineShove>()?.Stop();
        }

        public float DistanceTo(Vector3 worldPosition)
        {
            Vector3 delta = transform.position - worldPosition;
            delta.y = 0f;
            return delta.magnitude;
        }
    }
}
