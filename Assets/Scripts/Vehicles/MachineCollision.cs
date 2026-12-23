using Farm3D.Core;
using UnityEngine;

namespace Farm3D.Vehicles
{
    /// <summary>
    /// Collision helpers for transform-driven machines. PhysX cannot stop a
    /// body whose transform is written every frame, so each towed attachment
    /// sweeps its real hull through the proposed pose and resolves any
    /// residual overlap explicitly. Buildings use non-convex MeshColliders:
    /// Physics.ComputePenetration supports those as the second collider as
    /// long as the first one is a box, which is exactly the setup here.
    /// </summary>
    public static class MachineCollision
    {
        private const int OverlapCapacity = 32;
        private const float Skin = 0.02f;
        private const float MaxPush = 2f;
        private static readonly Collider[] OverlapBuffer = new Collider[OverlapCapacity];

        /// <summary>
        /// World-space centre of a hull at a proposed pose. The hull itself is
        /// never moved while testing: a pose is passed in explicitly.
        /// </summary>
        public static Vector3 WorldCenter(
            BoxCollider hull,
            Vector3 position,
            Quaternion rotation)
        {
            Vector3 scale = hull.transform.lossyScale;
            return position + rotation * Vector3.Scale(hull.center, scale);
        }

        public static Vector3 WorldHalfExtents(BoxCollider hull)
        {
            Vector3 scale = hull.transform.lossyScale;
            return new Vector3(
                Mathf.Abs(hull.size.x * scale.x),
                Mathf.Abs(hull.size.y * scale.y),
                Mathf.Abs(hull.size.z * scale.z)) * 0.5f;
        }

        /// <summary>
        /// True when the hull at the given pose does not overlap any blocking
        /// collider. Ground, roads, loose props and the player are ignored.
        /// </summary>
        public static bool IsPoseClear(
            BoxCollider hull,
            Vector3 position,
            Quaternion rotation,
            Transform ignoreA,
            Transform ignoreB)
        {
            return FindBlocking(hull, position, rotation, ignoreA, ignoreB) == null;
        }

        /// <summary>
        /// Samples a translation + yaw change and stops at the last pose that
        /// does not overlap static geometry. Continuous BoxCast alone misses
        /// a trailer corner rotating into a thin fence rail, so the samples
        /// include the yaw sweep as well.
        /// </summary>
        public static bool SweepPose(
            BoxCollider hull,
            Vector3 fromPosition,
            Quaternion fromRotation,
            Vector3 toPosition,
            Quaternion toRotation,
            Transform ignoreA,
            Transform ignoreB,
            out Vector3 safePosition,
            out Quaternion safeRotation,
            out Collider blocker)
        {
            safePosition = toPosition;
            safeRotation = toRotation;
            blocker = null;

            if (hull == null)
            {
                return true;
            }

            // A pose that is already penetrating cannot be swept from: let
            // ResolveOverlap push it out instead of freezing the whole rig.
            if (FindBlocking(hull, fromPosition, fromRotation, ignoreA, ignoreB) != null)
            {
                return true;
            }

            float distance = Vector3.Distance(fromPosition, toPosition);
            float yawDelta = Mathf.Abs(Mathf.DeltaAngle(
                fromRotation.eulerAngles.y,
                toRotation.eulerAngles.y));
            int steps = Mathf.CeilToInt(Mathf.Max(distance / 0.15f, yawDelta / 2.5f));
            steps = Mathf.Clamp(steps, 1, 48);

            Vector3 lastPosition = fromPosition;
            Quaternion lastRotation = fromRotation;

            for (int i = 1; i <= steps; i++)
            {
                float t = i / (float)steps;
                Vector3 position = Vector3.LerpUnclamped(fromPosition, toPosition, t);
                Quaternion rotation = Quaternion.SlerpUnclamped(
                    fromRotation,
                    toRotation,
                    t);

                Collider hit = FindBlocking(hull, position, rotation, ignoreA, ignoreB);
                if (hit != null)
                {
                    blocker = hit;
                    safePosition = lastPosition;
                    safeRotation = lastRotation;
                    return false;
                }

                lastPosition = position;
                lastRotation = rotation;
            }

            return true;
        }

        /// <summary>
        /// Pushes the hull out of every blocking collider it currently
        /// overlaps. Returns the total horizontal displacement that was
        /// applied, so a towed attachment can hand the same correction to its
        /// tractor and keep the hitch glued.
        /// </summary>
        public static Vector3 ResolveOverlap(
            BoxCollider hull,
            Transform ignoreA,
            Transform ignoreB,
            int maxPasses)
        {
            Vector3 total = Vector3.zero;
            if (hull == null || !hull.enabled || !hull.gameObject.activeInHierarchy)
            {
                return total;
            }

            int passes = Mathf.Clamp(maxPasses, 1, 8);
            for (int pass = 0; pass < passes; pass++)
            {
                Vector3 position = hull.transform.position;
                Quaternion rotation = hull.transform.rotation;
                Vector3 center = WorldCenter(hull, position, rotation);
                Vector3 half = WorldHalfExtents(hull);
                int count = OverlapAt(hull, position, rotation);

                Collider deepest = null;
                Vector3 pushDirection = Vector3.zero;
                float pushDistance = 0f;

                for (int i = 0; i < count; i++)
                {
                    Collider other = OverlapBuffer[i];
                    if (!IsObstacle(
                            hull,
                            position,
                            rotation,
                            other,
                            ignoreA,
                            ignoreB))
                    {
                        continue;
                    }

                    if (!Physics.ComputePenetration(
                            hull,
                            position,
                            rotation,
                            other,
                            other.transform.position,
                            other.transform.rotation,
                            out Vector3 direction,
                            out float distance))
                    {
                        continue;
                    }

                    if (distance <= 0.0001f)
                    {
                        continue;
                    }

                    // A hull that is already inside a building's bounds has
                    // no trustworthy contact normal: the nearest wall may be
                    // behind it and repeated pushes just bounce it between
                    // walls. Exit through the closest side of the collider's
                    // bounds instead, which is guaranteed to end up outside
                    // the mesh for a building.
                    if (TryBoundsExit(
                            other,
                            center,
                            half,
                            out Vector3 exitDirection,
                            out float exitDistance))
                    {
                        if (exitDistance > pushDistance)
                        {
                            pushDistance = exitDistance;
                            pushDirection = exitDirection;
                            deepest = other;
                        }

                        continue;
                    }

                    // The trailer stays on the ground: ignore the vertical
                    // part of the separation vector and compensate its
                    // length so the horizontal move still clears the contact.
                    float horizontalLength = new Vector2(
                        direction.x,
                        direction.z).magnitude;
                    if (horizontalLength < 0.001f)
                    {
                        continue;
                    }

                    float horizontalDistance = distance / horizontalLength;
                    if (horizontalDistance > pushDistance)
                    {
                        pushDistance = horizontalDistance;
                        pushDirection = new Vector3(
                            direction.x,
                            0f,
                            direction.z) / horizontalLength;
                        deepest = other;
                    }
                }

                if (deepest == null)
                {
                    break;
                }

                float step = Mathf.Min(pushDistance + Skin, MaxPush);
                Vector3 before = hull.transform.position;
                Vector3 next = WorldBounds.Clamp(before + pushDirection * step);
                next.y = before.y;
                hull.transform.position = next;
                total += next - before;
                Physics.SyncTransforms();
            }

            return total;
        }

        /// <summary>
        /// When the hull centre is inside a collider's world bounds, returns
        /// the shortest horizontal move that takes the whole hull outside
        /// those bounds. A building mesh is contained by its bounds, so this
        /// is a reliable escape direction even when contact normals point
        /// back into the building interior.
        /// </summary>
        private static bool TryBoundsExit(
            Collider other,
            Vector3 center,
            Vector3 half,
            out Vector3 direction,
            out float distance)
        {
            direction = Vector3.zero;
            distance = 0f;

            Bounds bounds = other.bounds;
            if (!bounds.Contains(center))
            {
                return false;
            }

            float positiveX = bounds.max.x + half.x - center.x;
            float negativeX = center.x - (bounds.min.x - half.x);
            float positiveZ = bounds.max.z + half.z - center.z;
            float negativeZ = center.z - (bounds.min.z - half.z);

            float best = positiveX;
            direction = Vector3.right;

            if (negativeX < best)
            {
                best = negativeX;
                direction = Vector3.left;
            }

            if (positiveZ < best)
            {
                best = positiveZ;
                direction = Vector3.forward;
            }

            if (negativeZ < best)
            {
                best = negativeZ;
                direction = Vector3.back;
            }

            distance = Mathf.Max(0f, best);
            return true;
        }

        // Test a proposed chassis or rigid header pose without moving its transform.
        internal static Vector3 Separation(BoxCollider hull, Vector3 position, Quaternion rotation,
            VehicleController vehicle)
        {
            if (hull == null || !hull.enabled || !hull.gameObject.activeInHierarchy) return Vector3.zero;
            int count = OverlapAt(hull, position, rotation);
            Vector3 best = Vector3.zero;
            for (int i = 0; i < count; i++)
            {
                Collider other = OverlapBuffer[i];
                if (!IsObstacle(hull, position, rotation, other, vehicle.transform, null)
                    || vehicle.IgnoreContact(other)) continue;
                if (!Physics.ComputePenetration(hull, position, rotation, other,
                    other.transform.position, other.transform.rotation, out Vector3 axis, out float depth)
                    || depth < .0005f) continue;
                axis.y = 0;
                float length = axis.magnitude;
                if (length < .01f) continue;
                Vector3 offset = axis * ((depth / length + Skin) / length);
                if (offset.sqrMagnitude > best.sqrMagnitude) best = offset;
            }
            return best;
        }

        private static Collider FindBlocking(
            BoxCollider hull,
            Vector3 position,
            Quaternion rotation,
            Transform ignoreA,
            Transform ignoreB)
        {
            if (hull == null || !hull.enabled || !hull.gameObject.activeInHierarchy)
            {
                return null;
            }

            int count = OverlapAt(hull, position, rotation);
            Collider closest = null;
            float closestDistance = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                Collider other = OverlapBuffer[i];
                if (!IsObstacle(
                        hull,
                        position,
                        rotation,
                        other,
                        ignoreA,
                        ignoreB))
                {
                    continue;
                }

                if (Physics.ComputePenetration(
                        hull,
                        position,
                        rotation,
                        other,
                        other.transform.position,
                        other.transform.rotation,
                        out _,
                        out float distance))
                {
                    if (distance > 0.0001f && distance < closestDistance)
                    {
                        closestDistance = distance;
                        closest = other;
                    }
                }
                else
                {
                    // The first collider is always a box, so this should not
                    // happen for real geometry. Treat a raw overlap as a hit
                    // to stay on the safe side.
                    closestDistance = 0f;
                    closest = other;
                    break;
                }
            }

            return closest;
        }

        private static int OverlapAt(
            BoxCollider hull,
            Vector3 position,
            Quaternion rotation)
        {
            Vector3 center = WorldCenter(hull, position, rotation);
            Vector3 half = WorldHalfExtents(hull);
            return Physics.OverlapBoxNonAlloc(
                center,
                half,
                OverlapBuffer,
                rotation,
                ~0,
                QueryTriggerInteraction.Ignore);
        }

        private static bool IsObstacle(
            BoxCollider hull,
            Vector3 position,
            Quaternion rotation,
            Collider other,
            Transform ignoreA,
            Transform ignoreB)
        {
            if (other == null || other == hull || other.isTrigger)
            {
                return false;
            }

            Transform otherTransform = other.transform;
            Transform hullTransform = hull.transform;

            // Own model parts and the machine the hull is mounted on.
            if (otherTransform == hullTransform
                || otherTransform.IsChildOf(hullTransform)
                || hullTransform.IsChildOf(otherTransform))
            {
                return false;
            }

            if (ignoreA != null
                && (otherTransform == ignoreA || otherTransform.IsChildOf(ignoreA)))
            {
                return false;
            }

            if (ignoreB != null
                && (otherTransform == ignoreB || otherTransform.IsChildOf(ignoreB)))
            {
                return false;
            }

            // Loose props are moved by PushUtility / the solver. They must not
            // act as immovable walls for a towed machine.
            if (other.gameObject.layer == MassBody.PushableLayer)
            {
                return false;
            }

            // The farmer capsule may stand in front of a trailer; it should
            // not be able to push the whole rig backwards.
            if (other is CharacterController)
            {
                return false;
            }

            // Ignore ground, roads and field surfaces below the hull. A real
            // wall or fence always rises above the hull bottom.
            Vector3 center = WorldCenter(hull, position, rotation);
            Vector3 half = WorldHalfExtents(hull);
            float hullBottom = center.y - half.y;
            if (other.bounds.max.y <= hullBottom + 0.1f)
            {
                return false;
            }

            return true;
        }
    }
}
