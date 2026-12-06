using Farm3D.Core;
using UnityEngine;

namespace Farm3D.Vehicles
{
    /// <summary>
    /// Lets a moving tractor nudge parked machines out of the way. Vehicles,
    /// trailers and implements use deterministic transform motion, so a real
    /// Rigidbody impact cannot move them; this component applies the shove
    /// manually while keeping the arcade driving model stable.
    /// </summary>
    public sealed class MachineShove : MonoBehaviour
    {
        private VehicleController _vehicle;
        private TrailerController _trailer;
        private ImplementController _implement;
        private Vector3 _velocity;

        public float MassKg { get; private set; } = 4000f;
        public bool IsLocked =>
            (_vehicle != null && _vehicle.IsDriverActive)
            || (_trailer != null && _trailer.IsAttached)
            || (_implement != null && _implement.IsAttached);

        public void Configure()
        {
            _vehicle = GetComponent<VehicleController>();
            _trailer = GetComponent<TrailerController>();
            _implement = GetComponent<ImplementController>();
            MassKg = MassBody.GetMass(this, 4000f);
        }

        /// <summary>
        /// Called by the ramming vehicle. Returns false for machines that are
        /// currently driven or hitched, so they stay solid.
        /// </summary>
        public bool Apply(
            Vector3 direction,
            float speedMps,
            float rammerMassKg,
            out float speedLoss)
        {
            speedLoss = 0f;
            if (IsLocked)
            {
                return false;
            }

            Vector3 vector = direction;
            vector.y = 0f;
            if (vector.sqrMagnitude < 0.0001f)
            {
                return false;
            }

            vector.Normalize();
            float ratio = rammerMassKg / Mathf.Max(1f, rammerMassKg + MassKg);
            float targetSpeed = Mathf.Clamp(
                Mathf.Abs(speedMps) * ratio * 1.15f,
                0.12f,
                1.6f);
            _velocity = vector * targetSpeed;
            speedLoss = Mathf.Clamp(MassKg / Mathf.Max(1f, rammerMassKg + MassKg) * 1.4f, 0.02f, 0.42f);
            return true;
        }

        public void Tick(float deltaTime)
        {
            float dt = Mathf.Clamp(deltaTime, 0f, 0.1f);
            if (dt <= 0f || _velocity.sqrMagnitude < 0.0001f)
            {
                return;
            }

            transform.position = WorldBounds.Clamp(transform.position + _velocity * dt);
            _velocity = Vector3.MoveTowards(_velocity, Vector3.zero, 2.2f * dt);
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        public void Stop()
        {
            _velocity = Vector3.zero;
        }
    }
}
