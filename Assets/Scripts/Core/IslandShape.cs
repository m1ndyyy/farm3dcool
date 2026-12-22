using UnityEngine;

namespace Farm3D.Core
{
    /// <summary>
    /// Shape of the farm island. The playable area used to be a hard square
    /// with four invisible walls; now the coast is a wavy outline around a
    /// rounded square, so the map reads as an island in the water while every
    /// field, road and building still fits inside.
    /// </summary>
    /// <remarks>
    /// The outline is a pure function of the angle: a rounded square base plus
    /// a positive chaos term, so the coast can only bulge outward and never
    /// cuts into the playable rectangle. That is what lets WorldBounds clamp
    /// to the island without ever trapping a machine that was legal before.
    /// </remarks>
    public static class IslandShape
    {
        /// <summary>Half-size of the rounded-square base the coast is built on.</summary>
        public const float BaseHalfExtent = 160f;

        /// <summary>Radius of the circular part blended into the base shape.</summary>
        public const float CircleRadius = 170f;

        /// <summary>How much of the square base survives in the mix, 0..1.</summary>
        public const float SquareWeight = 0.5f;

        /// <summary>Number of segments used for the mesh and the coast walls.</summary>
        public const int Segments = 96;

        /// <summary>How far outside the coastline the water starts.</summary>
        public const float ShoreMargin = 6f;

        /// <summary>Inset of the movement clamp from the coastline, in meters.</summary>
        public const float SafeInset = 4f;

        /// <summary>Lowest radius the outline can have, at the axes.</summary>
        public const float MinRadius = 165f;

        /// <summary>
        /// Distance from the island center to the coastline in the direction
        /// of the given angle (radians, measured from +X towards +Z).
        /// </summary>
        public static float RadiusAt(float angle)
        {
            float cos = Mathf.Abs(Mathf.Cos(angle));
            float sin = Mathf.Abs(Mathf.Sin(angle));

            // Distance to the border of the square [-Base, Base]^2 along this
            // direction. At the axes it is Base, on the diagonals Base*sqrt(2).
            float square = BaseHalfExtent / Mathf.Max(0.0001f, Mathf.Max(cos, sin));
            float rounded = Mathf.Lerp(CircleRadius, square, SquareWeight);

            // Positive chaos: bays and headlands. Three frequencies keep the
            // coastline from looking like a sine wave; the constant offset
            // guarantees the sum never goes negative, so the coast only ever
            // moves outward from the rounded square.
            float chaos = 16f
                          + 8f * Mathf.Sin(3f * angle + 0.7f)
                          + 5f * Mathf.Sin(5f * angle + 2.1f)
                          + 3f * Mathf.Sin(7f * angle + 4.3f);

            return rounded + chaos;
        }

        /// <summary>Radius of the coastline in the direction of a world point.</summary>
        public static float RadiusAtPoint(float x, float z)
        {
            return RadiusAt(Mathf.Atan2(z, x));
        }

        /// <summary>Distance from the center to the coast, minus the point's radius.</summary>
        public static float DepthInside(float x, float z)
        {
            return RadiusAtPoint(x, z) - Mathf.Sqrt(x * x + z * z);
        }

        /// <summary>True when the point is inside the island with the given inset.</summary>
        public static bool Contains(float x, float z, float inset = 0f)
        {
            return DepthInside(x, z) >= inset;
        }

        /// <summary>Point on the coastline at an angle (radians).</summary>
        public static Vector3 CoastPoint(float angle, float extraRadius = 0f)
        {
            float radius = RadiusAt(angle) + extraRadius;
            return new Vector3(
                Mathf.Cos(angle) * radius,
                0f,
                Mathf.Sin(angle) * radius);
        }

        /// <summary>
        /// Pulls a point back inside the island. A point already inside is
        /// returned unchanged; an outside point is slid towards the center
        /// along its own direction until it sits SafeInset inside the coast.
        /// </summary>
        public static Vector3 Clamp(Vector3 position)
        {
            float x = position.x;
            float z = position.z;
            float radius = Mathf.Sqrt(x * x + z * z);
            float limit = RadiusAtPoint(x, z) - SafeInset;

            if (radius <= limit)
            {
                return position;
            }

            if (radius < 0.001f)
            {
                return position;
            }

            float scale = Mathf.Max(0f, limit) / radius;
            position.x = x * scale;
            position.z = z * scale;
            return position;
        }
    }
}
