using System;
using System.Collections.Generic;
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
        public const int AttachmentLayer = 11;

        /// <summary>Hardest single hit wear: a full-speed head-on crash.</summary>
        public const float MaxImpactWearPercent = 15f;
        private const float ImpactMinSpeedMps = 2f;
        private const float ImpactCooldownSeconds = 1.2f;

        private float _maxForward = 11f;
        private float _maxReverse = 4.5f;
        private float _acceleration = 6.5f;
        private float _braking = 16f;
        private float _turnRate = 58f;
        private BoxCollider _chassis;
        private float _speed;
        private float _yaw;
        private float _lastBlockedToast;
        private float _impactCooldown;
        private bool _working;
        private Vector3 _bodyCenter = new Vector3(0f, 1f, 0f);
        private Vector3 _bodyHalfExtents = new Vector3(1.1f, 0.8f, 1.8f);
        private static readonly RaycastHit[] HitBuffer = new RaycastHit[32];
        private readonly List<BoxCollider> _sweepProbes = new List<BoxCollider>(3);
        // A trailer or implement detached at the hitch starts millimetres from
        // the chassis and can be pushed into an overlap by reversing. While
        // the boxes overlap the sweep ignores the detached hull so the machine
        // can always drive clear of it; movement that would dig deeper into
        // the hull is blocked instead. Entries are dropped after re-hitching
        // or once the machine has driven well clear of the abandoned hull.
        private const float DetachedGuardRangeM = 2.5f;
        private readonly List<BoxCollider> _detachedIgnores = new List<BoxCollider>(2);

        public string DisplayName { get; private set; } = "Техника";

        /// <summary>Id of the machine definition this vehicle was built from.</summary>
        public string MachineId { get; private set; } = string.Empty;

        /// <summary>Chassis box centre in vehicle space, used by the road sweep.</summary>
        public Vector3 BodyCenter => _bodyCenter;
        /// <summary>Chassis box half size in vehicle space, used by the road sweep.</summary>
        public Vector3 BodyHalfExtents => _bodyHalfExtents;
        public float FuelCapacityL { get; private set; } = 200f;
        public float FuelL { get; private set; }
        public float WearPercent { get; private set; }
        /// <summary>Wear added by the most recent crash, in percent.</summary>
        public float LastImpactWear { get; private set; }
        public float LastImpactSpeedMps { get; private set; }
        public float SpeedMps => _speed;
        public float SpeedKmh => Mathf.Abs(_speed) * 3.6f;

        /// <summary>Top forward speed in m/s, used to scale engine sound pitch.</summary>
        public float MaxSpeedMps => _maxForward;
        public float SteerInput { get; private set; }
        public bool IsMoving => Mathf.Abs(_speed) > 0.15f;
        public bool IsDriverActive { get; private set; }
        public IVehicleWorker Worker { get; set; }

        /// <summary>Mass marker used by pushes and collision momentum transfer.</summary>
        public float MassKg => MassBody.GetMass(this, 4000f);
        public bool LastMoveSlid { get; private set; }
        public float LastPushMassKg { get; private set; }
        public float LastShovedMassKg { get; private set; }

        public event Action<string> OnBlocked;
        public event Action OnFuelEmpty;
        public event Action<float> OnPushed;
        public event Action<float> OnShoved;
        public event Action<float> OnImpact;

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
            _chassis = GetComponent<BoxCollider>();
            DisplayName = displayName;
            _maxForward = Mathf.Max(1f, maxForward);
            _maxReverse = Mathf.Max(1f, maxReverse);
            _acceleration = Mathf.Max(0.5f, acceleration);
            _turnRate = Mathf.Max(5f, turnRate);
            FuelCapacityL = Mathf.Max(1f, fuelCapacityL);
            FuelL = Mathf.Clamp(fuelL, 0f, FuelCapacityL);
            gameObject.layer = layer;
        }

        /// <summary>
        /// Registers an extra collider that must clear the road before the
        /// chassis moves: the combine header or a hitched trailer. The arcade
        /// model moves them by transform, so their own solver contacts cannot
        /// stop the tractor; a sweep from the real collider can.
        /// </summary>
        public void RegisterSweepProbe(BoxCollider probe)
        {
            if (probe == null)
            {
                return;
            }

            if (!_sweepProbes.Contains(probe))
            {
                _sweepProbes.Add(probe);
            }

            // A re-hitched attachment is part of the rig again.
            _detachedIgnores.Remove(probe);
        }

        /// <summary>
        /// Sets the chassis box used by the road sweep. VehicleManager derives
        /// it from the model bounds, so a long combine or a short tractor stop
        /// at obstacles with their real body instead of one shared probe size.
        /// </summary>
        public void ConfigureBody(Vector3 center, Vector3 halfExtents)
        {
            _bodyCenter = center;
            _bodyHalfExtents = new Vector3(
                Mathf.Max(0.4f, halfExtents.x),
                Mathf.Max(0.4f, halfExtents.y),
                Mathf.Max(0.4f, halfExtents.z));
        }

        public void UnregisterSweepProbe(BoxCollider probe)
        {
            if (probe != null)
            {
                _sweepProbes.Remove(probe);
            }
        }

        /// <summary>
        /// Marks a just-detached trailer or implement as removable. While its
        /// hull overlaps the chassis the sweep ignores it so the tractor can
        /// drive clear; stepping further into it is refused. Once the hulls no
        /// longer overlap normal collision resumes, so it can still be hit or
        /// shoved from outside.
        /// </summary>
        public void IgnoreSweepCollider(BoxCollider collider)
        {
            if (collider == null || _detachedIgnores.Contains(collider))
            {
                return;
            }

            _detachedIgnores.Add(collider);
        }

        private static bool ChassisOverlaps(
            BoxCollider chassis,
            BoxCollider probe)
        {
            if (chassis == null || probe == null)
            {
                return false;
            }

            return Physics.ComputePenetration(
                chassis,
                chassis.transform.position,
                chassis.transform.rotation,
                probe,
                probe.transform.position,
                probe.transform.rotation,
                out _,
                out _);
        }

        /// <summary>
        /// Absorbs a collision correction coming from a towed trailer or
        /// implement. Their origin is the hitch, so the tractor must take the
        /// same translation to keep the rig connected; the current speed is
        /// dropped because the rig has just hit something.
        /// </summary>
        public void ApplyRigCorrection(Vector3 correction)
        {
            correction.y = 0f;
            if (correction.sqrMagnitude < 0.000001f)
            {
                return;
            }

            transform.position = WorldBounds.Clamp(transform.position + correction);
            _speed = 0f;
            Physics.SyncTransforms();
        }

        public void SetMachineId(string machineId)
        {
            MachineId = machineId ?? string.Empty;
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

            _impactCooldown = Mathf.Max(0f, _impactCooldown - dt);
            PruneDetachedIgnores();

            // Release shallow overlaps from saves, shoves or hitch corrections.
            // Bound the total correction so narrow gaps cannot cause teleportation.
            float budget = 6f * dt;
            for (int pass = 0; pass < 3 && budget > .001f; pass++)
            {
                Vector3 offset = SeparationAt(transform.rotation);
                if (offset == Vector3.zero) break;
                Vector3 correction = Vector3.ClampMagnitude(offset, budget);
                transform.position = WorldBounds.Clamp(transform.position + correction);
                budget -= correction.magnitude;
            }

            bool hasFuel = FuelL > 0f;
            // Worn machinery loses half its power by 100% wear: top forward
            // and reverse speed drop to half, so it drives about twice as slow.
            float power = hasFuel ? Mathf.Lerp(1f, 0.5f, Mathf.Clamp01(WearPercent / 100f)) : 0f;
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
                float turn = steer * _turnRate * (.35f + .65f * speedFactor) * reverseSign * dt;
                // Sample the arc before committing a turn. A blocked turn must
                // still allow straight travel, especially when reversing out.
                int samples = Mathf.CeilToInt(Mathf.Abs(turn) / 1.25f);
                for (int i = 0; i < samples; i++)
                {
                    float next = _yaw + turn / samples;
                    if (SeparationAt(Quaternion.Euler(0, next, 0)) != Vector3.zero) break;
                    _yaw = Mathf.Repeat(next, 360f);
                }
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

                if (!MoveStep(direction, step))
                {
                    _speed = 0f;
                }
            }

            transform.position = WorldBounds.Clamp(transform.position);

            if (hasFuel)
            {
                float load = 0.006f + Mathf.Abs(throttle) * 0.085f;
                if (_working)
                {
                    load += 0.025f;
                }

                FuelL = Mathf.Max(0f, FuelL - load * dt);

                // Stage 9 balance: a full plough/sow/fertilise/harvest cycle
                // used to wear the tractor by ~74% and the combine by ~19%.
                // Halving-and-more the rates keeps 100% wear (half speed) a
                // gradual state (~25% per hectare) and repair near 600 руб./ha.
                float distanceWear = Mathf.Abs(_speed) * dt * 0.002f;
                float workWear = _working ? dt * 0.015f : 0f;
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

        private bool MoveStep(Vector3 direction, float step)
        {
            LastMoveSlid = false;
            LastPushMassKg = 0f;
            LastShovedMassKg = 0f;

            if (BlocksDetachedHull(direction))
            {
                return false;
            }

            if (!TryFindBlockingHit(direction, step, out RaycastHit hit))
            {
                transform.position += direction * step;
                return true;
            }

            // Loose props are pushed with a momentum-based impulse instead of
            // stopping the tractor dead. The heavier the prop, the more speed
            // the vehicle loses, which gives the collision visible inertia.
            if (PushUtility.TryPush(
                    hit,
                    direction,
                    Mathf.Abs(_speed),
                    MassKg,
                    out float speedLoss))
            {
                LastPushMassKg = hit.collider.attachedRigidbody != null
                    ? hit.collider.attachedRigidbody.mass
                    : 0f;
                // Hitting even a light bale at speed shakes the machine; the
                // damage is deliberately milder than a solid wall.
                ApplyImpactWear(hit, direction, 0.35f);
                // The impact costs momentum and the vehicle only creeps into
                // the prop for a moment, so it cannot visually pass through the
                // crate while the crate is still accelerating away.
                _speed *= Mathf.Clamp01(1f - speedLoss - 0.35f);
                OnPushed?.Invoke(LastPushMassKg);
                transform.position += direction * (step * 0.3f);
                return true;
            }

            // Parked machines are kinematic transform-driven objects, so the
            // solver cannot move them. MachineShove applies a controlled nudge
            // and reports the target mass for HUD feedback and tests.
            MachineShove machine = hit.collider.GetComponentInParent<MachineShove>();
            if (machine != null
                && machine.Apply(
                    direction,
                    Mathf.Abs(_speed),
                    MassKg,
                    out float shoveLoss))
            {
                LastShovedMassKg = machine.MassKg;
                ApplyImpactWear(hit, direction, 0.5f);
                _speed *= Mathf.Clamp01(1f - shoveLoss - 0.18f);
                OnShoved?.Invoke(LastShovedMassKg);
                // The parked machine moves on its own tick. Never advance
                // through its current hull while waiting for that movement.
                float gap = Mathf.Max(0f, hit.distance - .02f);
                transform.position += direction * Mathf.Min(step * .22f, gap);
                return gap > .001f;
            }

            // Static obstacles: project the movement along the contact plane
            // so the vehicle slides along fences and buildings instead of
            // sticking to them. The hit itself wears the machine before the
            // slide step, but a glancing scrape does almost no damage.
            float impactWear = ApplyImpactWear(hit, direction, 1f);
            Vector3 slide = Vector3.ProjectOnPlane(direction, hit.normal);
            slide.y = 0f;
            if (slide.sqrMagnitude > 0.0004f)
            {
                float slideStep = step * slide.magnitude;
                slide.Normalize();
                if (!TryFindBlockingHit(slide, slideStep, out _))
                {
                    transform.position += slide * slideStep;
                    LastMoveSlid = true;
                    return true;
                }
            }

            if (impactWear <= 0.01f && Time.unscaledTime - _lastBlockedToast > 2f)
            {
                _lastBlockedToast = Time.unscaledTime;
                OnBlocked?.Invoke("Путь перекрыт.");
            }

            return false;
        }

        /// <summary>
        /// Converts the speed of a fresh contact into wear. The curve is
        /// intentionally forgiving: below 2 m/s nothing happens, a low-speed
        /// bump costs at most a couple of percent, and only a full-speed,
        /// head-on crash reaches the 15% cap.
        /// </summary>
        private float ApplyImpactWear(RaycastHit hit, Vector3 direction, float scale)
        {
            float speed = Mathf.Abs(_speed);
            if (speed < ImpactMinSpeedMps || _impactCooldown > 0f)
            {
                return 0f;
            }

            float alignment = Mathf.Clamp01(-Vector3.Dot(hit.normal, direction));
            if (alignment < 0.35f)
            {
                return 0f;
            }

            float speedFactor = Mathf.Clamp01(
                (speed - ImpactMinSpeedMps)
                / Mathf.Max(0.01f, _maxForward - ImpactMinSpeedMps));
            float wear = MaxImpactWearPercent
                         * Mathf.Pow(speedFactor, 1.5f)
                         * Mathf.Lerp(0.55f, 1f, alignment)
                         * Mathf.Clamp01(scale);
            if (wear < 0.05f)
            {
                return 0f;
            }

            WearPercent = Mathf.Clamp(WearPercent + wear, 0f, 100f);
            _impactCooldown = ImpactCooldownSeconds;
            LastImpactWear = wear;
            LastImpactSpeedMps = speed;
            OnImpact?.Invoke(wear);
            return wear;
        }

        private void PruneDetachedIgnores()
        {
            if (_detachedIgnores.Count == 0)
            {
                return;
            }

            BoxCollider chassis = GetComponent<BoxCollider>();
            for (int i = _detachedIgnores.Count - 1; i >= 0; i--)
            {
                BoxCollider probe = _detachedIgnores[i];
                bool drop = probe == null || !probe.gameObject.activeInHierarchy;
                if (!drop && chassis != null)
                {
                    Bounds hull = probe.bounds;
                    Vector3 onHull = hull.ClosestPoint(chassis.bounds.center);
                    Vector3 onChassis = chassis.bounds.ClosestPoint(onHull);
                    drop = (onChassis - onHull).sqrMagnitude
                           > DetachedGuardRangeM * DetachedGuardRangeM;
                }

                if (drop)
                {
                    _detachedIgnores.RemoveAt(i);
                }
            }
        }

        /// <summary>
        /// Refuses a step that would push the chassis deeper into a detached
        /// hull it already overlaps. Driving away from the hull stays allowed
        /// and is ignored by the sweep, so the machine can never wedge itself.
        /// </summary>
        private bool BlocksDetachedHull(Vector3 direction)
        {
            if (_detachedIgnores.Count == 0)
            {
                return false;
            }

            BoxCollider chassis = GetComponent<BoxCollider>();
            if (chassis == null)
            {
                return false;
            }

            Quaternion orientation = Quaternion.Euler(0f, _yaw, 0f);
            Vector3 origin = transform.position + orientation * _bodyCenter;
            Vector3 flatDirection = direction;
            flatDirection.y = 0f;
            if (flatDirection.sqrMagnitude < 0.000001f)
            {
                return false;
            }

            flatDirection.Normalize();
            for (int i = 0; i < _detachedIgnores.Count; i++)
            {
                BoxCollider probe = _detachedIgnores[i];
                if (probe == null
                    || !ChassisOverlaps(chassis, probe)
                    || !IsBehind(probe))
                {
                    continue;
                }

                Vector3 toHull = probe.bounds.center - origin;
                toHull.y = 0f;
                if (Vector3.Dot(flatDirection, toHull) > 0.01f)
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsDetachedIgnore(Collider collider)
        {
            if (collider == null || _detachedIgnores.Count == 0)
            {
                return false;
            }

            BoxCollider chassis = GetComponent<BoxCollider>();
            if (chassis == null)
            {
                return false;
            }

            Transform hit = collider.transform;
            for (int i = 0; i < _detachedIgnores.Count; i++)
            {
                BoxCollider probe = _detachedIgnores[i];
                if (probe != null
                    && (collider == probe || hit.IsChildOf(probe.transform))
                    && IsBehind(probe)
                    && ChassisOverlaps(chassis, probe))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Detached attachments hang behind the tractor. A stale guard left on
        /// a trailer that was later teleported to another spot must not hide it
        /// from the sweep when it now sits in front of the machine.
        /// </summary>
        private bool IsBehind(BoxCollider probe)
        {
            return transform.InverseTransformPoint(probe.bounds.center).z < 0.25f;
        }

        internal bool IgnoreContact(Collider other) => IsOwnAttachment(other) || IsDetachedIgnore(other);

        private Vector3 SeparationAt(Quaternion rotation)
        {
            Vector3 best = MachineCollision.Separation(_chassis, transform.position, rotation, this);
            Quaternion delta = rotation * Quaternion.Inverse(transform.rotation);
            foreach (BoxCollider probe in _sweepProbes)
            {
                // Articulated trailers and tools already sweep their own poses.
                if (probe == null || !probe.transform.IsChildOf(transform)) continue;
                Vector3 pivot = transform.position + delta * (probe.transform.position - transform.position);
                Vector3 offset = MachineCollision.Separation(probe, pivot, delta * probe.transform.rotation, this);
                if (offset.sqrMagnitude > best.sqrMagnitude) best = offset;
            }
            return best;
        }

        // Unity reports an initial overlap as a zero-distance hit with a
        // synthetic normal opposite the cast, even when moving out of it.
        private static bool Escaping(BoxCollider hull, RaycastHit hit, Vector3 travel)
        {
            if (hit.distance > .0001f || hull == null) return false;
            Collider other = hit.collider;
            if (!Physics.ComputePenetration(hull, hull.transform.position, hull.transform.rotation,
                other, other.transform.position, other.transform.rotation, out Vector3 normal, out _))
                return false;
            return Vector3.Dot(normal, travel) > .001f;
        }

        private bool TryFindBlockingHit(
            Vector3 direction,
            float distance,
            out RaycastHit blockingHit)
        {
            blockingHit = default;
            Quaternion orientation = Quaternion.Euler(0f, _yaw, 0f);
            Vector3 origin = transform.position + orientation * _bodyCenter;
            Vector3 halfExtents = _bodyHalfExtents;

            int count = Physics.BoxCastNonAlloc(
                origin,
                halfExtents,
                direction,
                HitBuffer,
                orientation,
                distance + .035f,
                ~0,
                QueryTriggerInteraction.Ignore);

            float closest = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                Collider hit = HitBuffer[i].collider;
                if (hit == null || IsDetachedIgnore(hit))
                {
                    continue;
                }

                Transform hitTransform = hit.transform;
                if (hitTransform == transform || hitTransform.IsChildOf(transform))
                {
                    continue;
                }

                if (IsOwnAttachment(hit))
                {
                    continue;
                }

                if (HitBuffer[i].distance < closest && !Escaping(_chassis, HitBuffer[i], direction))
                {
                    closest = HitBuffer[i].distance;
                    blockingHit = HitBuffer[i];
                }
            }

            // Attachments sit outside the chassis box: the header hangs in
            // front of the combine and a hitched trailer follows behind the
            // tractor. Sweep their real box colliders along the same step so
            // the rig stops before the attachment clips through the obstacle.
            for (int probeIndex = 0; probeIndex < _sweepProbes.Count; probeIndex++)
            {
                BoxCollider probe = _sweepProbes[probeIndex];
                if (probe == null || !probe.enabled || !probe.gameObject.activeInHierarchy)
                {
                    continue;
                }

                Vector3 lossyScale = probe.transform.lossyScale;
                Vector3 probeHalfExtents = new Vector3(
                    Mathf.Abs(probe.size.x * lossyScale.x),
                    Mathf.Abs(probe.size.y * lossyScale.y),
                    Mathf.Abs(probe.size.z * lossyScale.z)) * 0.5f;
                int probeCount = Physics.BoxCastNonAlloc(
                    probe.transform.TransformPoint(probe.center),
                    probeHalfExtents,
                    direction,
                    HitBuffer,
                    probe.transform.rotation,
                    distance + .035f,
                    ~0,
                    QueryTriggerInteraction.Ignore);

                for (int i = 0; i < probeCount; i++)
                {
                    Collider hit = HitBuffer[i].collider;
                    if (hit == null || IsDetachedIgnore(hit))
                    {
                        continue;
                    }

                    Transform hitTransform = hit.transform;
                    if (hitTransform == transform
                        || hitTransform == probe.transform
                        || hitTransform.IsChildOf(transform)
                        || IsOwnAttachment(hit))
                    {
                        continue;
                    }

                    if (HitBuffer[i].distance < closest && !Escaping(probe, HitBuffer[i], direction))
                    {
                        closest = HitBuffer[i].distance;
                        blockingHit = HitBuffer[i];
                    }
                }
            }

            return blockingHit.collider != null;
        }

        private bool IsOwnAttachment(Collider collider)
        {
            TrailerController trailer = collider.GetComponentInParent<TrailerController>();
            if (trailer != null && trailer.Tractor == this)
            {
                return true;
            }

            ImplementController implement = collider.GetComponentInParent<ImplementController>();
            return implement != null && implement.Tractor == this;
        }

        public void Teleport(Vector3 position, float yaw)
        {
            _yaw = yaw;
            _speed = 0f;
            _impactCooldown = 0f;
            transform.position = new Vector3(position.x, 0.05f, position.z);
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            GetComponent<MachineShove>()?.Stop();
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
            _impactCooldown = 0f;
            LastImpactWear = 0f;
            LastImpactSpeedMps = 0f;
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
