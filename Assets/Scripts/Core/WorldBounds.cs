using UnityEngine;

namespace Farm3D.Core
{
    /// <summary>
    /// Shared playable-area limits. The farm now sits on an island, so the
    /// limits follow the wavy coastline from IslandShape instead of a square.
    /// The invisible coast walls do the real blocking; the clamp here is a
    /// fallback for fast movers and teleports.
    /// </summary>
    public static class WorldBounds
    {
        /// <summary>
        /// Old square wall distance. Kept for compatibility with tools that
        /// still report the historic boundary size; the coast walls replaced it.
        /// </summary>
        public const float WallHalfExtent = IslandShape.BaseHalfExtent;

        /// <summary>Inset of the movement clamp from the coastline.</summary>
        public const float SafeHalfExtent = IslandShape.BaseHalfExtent - IslandShape.SafeInset;

        public static Vector3 Clamp(Vector3 position)
        {
            return IslandShape.Clamp(position);
        }

        public static bool Contains(Vector3 position)
        {
            return IslandShape.Contains(position.x, position.z, IslandShape.SafeInset);
        }
    }
}
