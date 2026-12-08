using UnityEngine;

namespace Farm3D.Core
{
    /// <summary>
    /// Converts the momentum of the arcade vehicles and the player into
    /// impulses on dynamic Rigidbody props. Static obstacles are handled by
    /// the caller, which keeps the kinematic driving model deterministic.
    /// </summary>
    public static class PushUtility
    {
        /// <summary>
        /// Pushes a dynamic collider hit by a vehicle box cast. Returns true
        /// when the object can move, so the vehicle keeps rolling through it.
        /// </summary>
        public static bool TryPush(
            RaycastHit hit,
            Vector3 direction,
            float speedMps,
            float vehicleMassKg,
            out float speedLoss)
        {
            speedLoss = 0f;

            Rigidbody body = hit.collider != null ? hit.collider.attachedRigidbody : null;
            if (body == null || body.isKinematic)
            {
                return false;
            }

            Vector3 pushDirection = direction;
            pushDirection.y = 0f;
            if (pushDirection.sqrMagnitude < 0.0001f)
            {
                return false;
            }

            pushDirection.Normalize();

            // Arcade momentum: the vehicle can only impart a limited speed to
            // the prop. Mass matters twice - a heavier prop gets less speed and
            // costs the vehicle more momentum. The prop is never launched
            // faster than a few m/s, so ramming feels heavy rather than silly.
            float massRatio = vehicleMassKg
                              / Mathf.Max(1f, vehicleMassKg + body.mass * 80f);
            float desiredSpeed = Mathf.Clamp(
                Mathf.Abs(speedMps) * massRatio,
                0.35f,
                3.2f);
            float along = Vector3.Dot(body.linearVelocity, pushDirection);
            float add = Mathf.Clamp(desiredSpeed - along, 0f, desiredSpeed);
            body.WakeUp();
            if (add > 0.01f)
            {
                body.AddForceAtPosition(
                    pushDirection * (body.mass * add),
                    hit.point,
                    ForceMode.Impulse);
            }

            speedLoss = add > 0.01f
                ? Mathf.Clamp(
                    body.mass / Mathf.Max(1f, vehicleMassKg + body.mass) * 4f,
                    0.005f,
                    0.3f)
                : 0f;
            return true;
        }

        /// <summary>
        /// CharacterController does not push rigidbodies by itself, so the
        /// player applies a small continuous force while walking into props.
        /// </summary>
        public static void PushByPlayer(
            Rigidbody body,
            Vector3 direction,
            Vector3 point,
            float playerMassKg,
            float speedMps)
        {
            if (body == null || body.isKinematic)
            {
                return;
            }

            Vector3 pushDirection = direction;
            pushDirection.y = 0f;
            if (pushDirection.sqrMagnitude < 0.0001f)
            {
                return;
            }

            pushDirection.Normalize();
            float force = playerMassKg * Mathf.Max(0.6f, speedMps) * 0.9f;
            body.WakeUp();
            body.AddForceAtPosition(pushDirection * force, point, ForceMode.Force);
        }
    }
}
