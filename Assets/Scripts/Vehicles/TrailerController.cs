using Farm3D.Core;
using Farm3D.Economy;
using UnityEngine;

namespace Farm3D.Vehicles
{
    /// <summary>
    /// Grain trailer. The trailer is not parented to the tractor: its origin
    /// sits on the moving hitch point and its yaw follows through a spring, so
    /// it swings realistically behind the tractor instead of looking glued on.
    /// Right after hitching the trailer is drawn to the hitch over a fraction
    /// of a second instead of snapping there.
    /// </summary>
    public sealed class TrailerController : MonoBehaviour
    {
        // Docking only runs for a real hitch approach. Anything farther than
        // the hitch radius (a teleport or a scripted test move) is still
        // placed instantly, so nothing ever flies across the map.
        private const float DockReachM = 6f;
        private const float DockDuration = 0.45f;
        private const float DockSnapM = 0.03f;

        private Transform _vehiclesRoot;
        private readonly Vector3 _hitchLocal = new Vector3(0f, 0.02f, -1.35f);
        private float _yawVelocity;
        private float _measuredSpeedMps;
        private Vector3 _dockStart;
        private float _dockStartYaw;
        private float _dockTime;
        private bool _docking;
        private BoxCollider _hull;

        public CargoHold Cargo { get; private set; }
        public bool IsAttached { get; private set; }
        public VehicleController Tractor { get; private set; }
        public BoxCollider Hull => _hull;

        /// <summary>
        /// Grain pile drawn inside the bed; null when the model is missing.
        /// </summary>
        public TrailerGrainVisual Grain { get; internal set; }

        private void Awake()
        {
            _hull = GetComponent<BoxCollider>();
        }

        /// <summary>
        /// Pushes the trailer out of any static geometry it still overlaps and
        /// hands the same correction to the tractor. The trailer origin is the
        /// hitch, so moving only the trailer would detach the tongue; moving
        /// both keeps the rig together and stops the next frame from snapping
        /// the trailer straight back into the wall.
        /// </summary>
        private void ResolveRigOverlap()
        {
            if (_hull == null || !_hull.enabled || Tractor == null)
            {
                return;
            }

            for (int pass = 0; pass < 3; pass++)
            {
                Vector3 correction = MachineCollision.ResolveOverlap(
                    _hull,
                    Tractor.transform,
                    null,
                    1);
                if (correction.sqrMagnitude < 0.000001f)
                {
                    break;
                }

                Tractor.ApplyRigCorrection(correction);
                transform.position = HitchPoint;
                Physics.SyncTransforms();
            }
        }

        private void ResolveDockedOverlap()
        {
            if (_hull == null || !_hull.enabled)
            {
                return;
            }

            MachineCollision.ResolveOverlap(
                _hull,
                Tractor != null ? Tractor.transform : null,
                null,
                2);
            Physics.SyncTransforms();
        }

        private void MeasureSpeed(Vector3 previousPosition, float dt)
        {
            if (dt <= 0f)
            {
                return;
            }

            Vector3 motion = transform.position - previousPosition;
            motion.y = 0f;
            _measuredSpeedMps = Mathf.Clamp(
                Vector3.Dot(motion, transform.forward) / dt,
                -20f,
                20f);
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

            // A real hitch approach is close, so the trailer is drawn to the
            // hitch over a few frames. A far jump (teleport, scripted test)
            // still snaps, otherwise the trailer would fly across the yard.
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

            tractor.RegisterSweepProbe(_hull);
            Physics.SyncTransforms();
        }

        public void Detach()
        {
            if (!IsAttached)
            {
                return;
            }

            VehicleController tractor = Tractor;
            tractor?.UnregisterSweepProbe(_hull);
            tractor?.IgnoreSweepCollider(_hull);
            IsAttached = false;
            Tractor = null;
            _yawVelocity = 0f;
            _measuredSpeedMps = 0f;
            _docking = false;
            _dockTime = 0f;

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
        /// follows through a damped spring. The move from the previous pose
        /// to the new one is swept in translation and yaw: if the trailer
        /// would swing into a wall, the rig stops at the last clear sample
        /// instead of letting the model pass through it. Public for batchmode
        /// smoke tests.
        /// </summary>
        public void FollowTick(float deltaTime)
        {
            if (!IsAttached || Tractor == null)
            {
                return;
            }

            float dt = Mathf.Clamp(deltaTime, 0f, 0.1f);
            Vector3 previousPosition = transform.position;
            Quaternion previousRotation = transform.rotation;
            Vector3 hitch = HitchPoint;
            float currentYaw = transform.eulerAngles.y;
            float targetYaw = Tractor.transform.eulerAngles.y;

            if (_docking)
            {
                // Eased slide onto the hitch: the trailer rolls the last few
                // metres into place instead of appearing behind the tractor.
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

                ResolveDockedOverlap();
                MeasureSpeed(previousPosition, dt);
                return;
            }

            float desiredYaw = currentYaw;
            if (dt > 0f)
            {
                float error = Mathf.DeltaAngle(currentYaw, targetYaw);
                _yawVelocity += error * 26f * dt;
                _yawVelocity *= Mathf.Exp(-6.5f * dt);
                _yawVelocity = Mathf.Clamp(_yawVelocity, -180f, 180f);
                desiredYaw = currentYaw + _yawVelocity * dt;
            }

            Quaternion desiredRotation = Quaternion.Euler(0f, desiredYaw, 0f);

            if (dt > 0f
                && !MachineCollision.SweepPose(
                    _hull,
                    previousPosition,
                    previousRotation,
                    hitch,
                    desiredRotation,
                    Tractor.transform,
                    null,
                    out Vector3 safePosition,
                    out Quaternion safeRotation,
                    out _))
            {
                // Pull the tractor back by the uncovered part of its step so
                // the hitch stays exactly on the trailer origin. This is what
                // stops the rig at a fence instead of stretching the tongue.
                Vector3 correction = safePosition - hitch;
                correction.y = 0f;
                Tractor.ApplyRigCorrection(correction);
                _yawVelocity = 0f;
                hitch = HitchPoint;
                desiredRotation = Quaternion.Euler(
                    0f,
                    safeRotation.eulerAngles.y,
                    0f);
            }

            transform.position = hitch;
            transform.rotation = desiredRotation;

            if (dt <= 0f)
            {
                return;
            }

            // Rare residual overlaps (docking, a pose that already started
            // inside geometry) are resolved along with the tractor too.
            ResolveRigOverlap();
            MeasureSpeed(previousPosition, dt);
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

        /// <summary>
        /// Rotates the trailer around its own origin by the given yaw degrees.
        /// The hitch offset follows the rotation, so a parked trailer can be
        /// turned to face the tractor from another side — for example with the
        /// hitch facing left instead of pointing straight ahead.
        /// While attached the hitch stays glued to the tractor, so this only
        /// shapes the parked orientation.
        /// </summary>
        public void RotateYaw(float degrees)
        {
            float currentYaw = transform.eulerAngles.y;
            transform.rotation = Quaternion.Euler(0f, currentYaw + degrees, 0f);
            _yawVelocity = 0f;
        }

        public float DistanceTo(Vector3 worldPosition)
        {
            Vector3 delta = transform.position - worldPosition;
            delta.y = 0f;
            return delta.magnitude;
        }
    }
}
