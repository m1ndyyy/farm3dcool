using UnityEngine;

namespace Farm3D.Core
{
    /// <summary>
    /// Shared playable-area limits. Invisible walls are built at the edge and
    /// movement code clamps to the slightly smaller safe area as a fallback.
    /// </summary>
    public static class WorldBounds
    {
        public const float WallHalfExtent = 145f;
        public const float SafeHalfExtent = 143.5f;

        public static Vector3 Clamp(Vector3 position)
        {
            position.x = Mathf.Clamp(position.x, -SafeHalfExtent, SafeHalfExtent);
            position.z = Mathf.Clamp(position.z, -SafeHalfExtent, SafeHalfExtent);
            return position;
        }

        public static bool Contains(Vector3 position)
        {
            return position.x >= -SafeHalfExtent
                   && position.x <= SafeHalfExtent
                   && position.z >= -SafeHalfExtent
                   && position.z <= SafeHalfExtent;
        }
    }
}
