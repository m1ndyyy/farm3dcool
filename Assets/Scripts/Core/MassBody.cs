using UnityEngine;

namespace Farm3D.Core
{
    /// <summary>
    /// Lightweight mass marker used by the arcade physics layer. Vehicles keep
    /// their deterministic transform movement, while loose props get a real
    /// Rigidbody so the player and machinery can push them around.
    /// </summary>
    public sealed class MassBody : MonoBehaviour
    {
        /// <summary>Layer used by loose props so kinematic vehicles push them via casts, not solver overlap.</summary>
        public const int PushableLayer = 10;

        public float MassKg = 100f;
        public bool Pushable;
        public Rigidbody Body;

        public static MassBody Attach(
            GameObject target,
            float massKg,
            bool pushable,
            bool addRigidbody)
        {
            if (target == null)
            {
                return null;
            }

            MassBody mass = target.GetComponent<MassBody>();
            if (mass == null)
            {
                mass = target.AddComponent<MassBody>();
            }

            mass.MassKg = Mathf.Max(0.1f, massKg);
            mass.Pushable = pushable;

            if (pushable)
            {
                Transform[] parts = target.GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < parts.Length; i++)
                {
                    parts[i].gameObject.layer = PushableLayer;
                }
            }

            if (addRigidbody)
            {
                Rigidbody body = target.GetComponent<Rigidbody>();
                if (body == null)
                {
                    body = target.AddComponent<Rigidbody>();
                }

                body.mass = mass.MassKg;
                body.useGravity = pushable;
                body.isKinematic = !pushable;
                body.linearDamping = pushable ? 0.9f : 0f;
                body.angularDamping = pushable ? 2.6f : 0.05f;
                body.maxDepenetrationVelocity = pushable ? 2f : 0.5f;
                body.interpolation = pushable
                    ? RigidbodyInterpolation.Interpolate
                    : RigidbodyInterpolation.None;
                body.collisionDetectionMode = pushable
                    ? CollisionDetectionMode.ContinuousDynamic
                    : CollisionDetectionMode.Discrete;
                mass.Body = body;
            }

            return mass;
        }

        public static float GetMass(Component component, float fallback = 1000f)
        {
            if (component == null)
            {
                return fallback;
            }

            MassBody body = component.GetComponent<MassBody>();
            return body != null ? body.MassKg : fallback;
        }

        public static bool IsPushable(Collider collider)
        {
            if (collider == null)
            {
                return false;
            }

            Rigidbody body = collider.attachedRigidbody;
            return body != null && !body.isKinematic;
        }
    }
}
