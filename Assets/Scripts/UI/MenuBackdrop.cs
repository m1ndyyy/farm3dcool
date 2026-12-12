using UnityEngine;

namespace Farm3D.UI
{
    /// <summary>
    /// Title-screen artwork generated in code: a warm farm sunset with a
    /// gradient sky, low sun, clouds, layered hills, striped fields, a barn,
    /// a silo, trees and a small tractor. Nothing is imported, so the menu
    /// keeps the project's "no extra art assets" rule and looks the same on
    /// every machine.
    /// </summary>
    public static class MenuBackdrop
    {
        private const int Width = 1024;
        private const int Height = 576;

        private static Sprite _sprite;

        public static Sprite Get()
        {
            if (_sprite != null)
            {
                return _sprite;
            }

            _sprite = Build();
            return _sprite;
        }

        // Sky stops: bottom (horizon) to top.
        private static readonly Color Horizon = new Color(0.98f, 0.70f, 0.44f);
        private static readonly Color MidSky = new Color(0.46f, 0.40f, 0.46f);
        private static readonly Color HighSky = new Color(0.17f, 0.22f, 0.36f);
        private static readonly Color TopSky = new Color(0.06f, 0.09f, 0.18f);

        private static readonly Color SunColor = new Color(1.00f, 0.90f, 0.70f);
        private static readonly Color CloudLit = new Color(1.00f, 0.82f, 0.66f);
        private static readonly Color CloudShade = new Color(0.48f, 0.44f, 0.52f);

        private static readonly Color HillFar = new Color(0.36f, 0.42f, 0.40f);
        private static readonly Color HillNear = new Color(0.20f, 0.29f, 0.22f);
        private static readonly Color FieldNear = new Color(0.17f, 0.26f, 0.14f);
        private static readonly Color FieldFar = new Color(0.52f, 0.50f, 0.27f);

        private static readonly Color BarnBody = new Color(0.30f, 0.19f, 0.15f);
        private static readonly Color BarnRoof = new Color(0.22f, 0.14f, 0.12f);
        private static readonly Color BarnLit = new Color(0.62f, 0.36f, 0.24f);
        private static readonly Color SiloBody = new Color(0.68f, 0.64f, 0.56f);
        private static readonly Color SiloShade = new Color(0.42f, 0.40f, 0.36f);
        private static readonly Color TreeDark = new Color(0.13f, 0.21f, 0.15f);
        private static readonly Color TreeLit = new Color(0.27f, 0.38f, 0.22f);

        private static Sprite Build()
        {
            var pixels = new Color[Width * Height];

            for (int y = 0; y < Height; y++)
            {
                float v = (y + 0.5f) / Height;
                for (int x = 0; x < Width; x++)
                {
                    float u = (x + 0.5f) / Width;
                    pixels[y * Width + x] = Shade(u, v);
                }
            }

            var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
            {
                name = "Farm3D Menu Backdrop",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            var colors = new Color32[pixels.Length];
            for (int i = 0; i < pixels.Length; i++)
            {
                colors[i] = pixels[i];
            }

            texture.SetPixels32(colors);
            texture.Apply(false, true);

            Sprite sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, Width, Height),
                new Vector2(0.5f, 0.5f),
                100f);
            sprite.name = "Farm3D Menu Backdrop";
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private static Color Shade(float u, float v)
        {
            Color color = Sky(v);

            color = AddSun(color, u, v);
            color = AddClouds(color, u, v);

            float hillFar = 0.548f
                            + 0.016f * Mathf.Sin(u * 5.1f + 0.8f)
                            + 0.009f * Mathf.Sin(u * 11.3f + 2.2f);
            float hillNear = 0.520f
                             + 0.013f * Mathf.Sin(u * 3.7f + 2.6f)
                             + 0.007f * Mathf.Sin(u * 9.1f + 0.4f);

            if (v < hillFar)
            {
                float haze = Mathf.Clamp01((hillFar - v) / 0.12f);
                color = Color.Lerp(
                    Color.Lerp(Horizon, HillFar, 0.45f),
                    HillFar,
                    haze);
            }

            if (v < hillNear)
            {
                float haze = Mathf.Clamp01((hillNear - v) / 0.09f);
                color = Color.Lerp(HillFar, HillNear, haze);
            }

            // The props draw themselves and check their own bounds, so they
            // keep their full silhouette even where the hill line wobbles.
            color = ShadeField(color, u, v, hillNear);
            color = ShadeFence(color, u, v);
            color = ShadeBarn(color, u, v);
            color = ShadeSilo(color, u, v);
            color = ShadeTrees(color, u, v);
            color = ShadeTractor(color, u, v);

            // Soft vignette plus a gentle darkening toward the right edge,
            // where the menu card sits, so white text stays readable.
            float dx = (u - 0.5f) * 1.12f;
            float dy = v - 0.5f;
            float vignette = Mathf.Clamp01(1f - 0.55f * (dx * dx * 1.35f + dy * dy * 1.8f));
            float rightShade = 1f - 0.22f * SmoothStep(0.42f, 1.0f, u);
            color *= vignette * rightShade;
            color = AddGroundShade(color, u, v);
            color.a = 1f;
            return color;
        }

        /// <summary>
        /// Darkens the ground under the title block and adds a vertical
        /// gradient behind the menu card, so both stay readable on any sky.
        /// </summary>
        private static Color AddGroundShade(Color color, float u, float v)
        {
            if (v < 0.55f)
            {
                float depth = 1f - v / 0.55f;
                float left = SmoothStep(0.52f, 0.0f, u) * depth;
                color = Color.Lerp(color, new Color(0.05f, 0.08f, 0.06f), left * 0.42f);
            }

            float right = SmoothStep(0.62f, 1.0f, u) * 0.55f;
            color = Color.Lerp(color, new Color(0.04f, 0.06f, 0.05f), right);
            return color;
        }

        private static Color Sky(float v)
        {
            if (v > 0.78f)
            {
                return Color.Lerp(HighSky, TopSky, (v - 0.78f) / 0.22f);
            }

            if (v > 0.62f)
            {
                return Color.Lerp(MidSky, HighSky, (v - 0.62f) / 0.16f);
            }

            return Color.Lerp(Horizon, MidSky, Mathf.Clamp01((v - 0.46f) / 0.16f));
        }

        private static Color AddSun(Color color, float u, float v)
        {
            const float cx = 0.705f;
            const float cy = 0.592f;
            const float radius = 0.050f;

            float dx = u - cx;
            float dy = (v - cy) * 1.05f;
            float distance = Mathf.Sqrt(dx * dx + dy * dy);

            float glow = Mathf.Clamp01(1f - distance / (radius * 7.5f));
            glow = glow * glow * glow;
            color += SunColor * glow * 0.85f;

            float halo = Mathf.Clamp01(1f - Mathf.Abs(distance - radius * 1.6f) / (radius * 1.1f));
            color += SunColor * halo * 0.25f;

            if (distance < radius)
            {
                float core = Mathf.Clamp01((radius - distance) / (radius * 0.55f));
                color = Color.Lerp(color, SunColor, core);
            }

            return color;
        }

        private static readonly Vector4[] Clouds =
        {
            new Vector4(0.14f, 0.845f, 0.20f, 0.030f),
            new Vector4(0.44f, 0.885f, 0.26f, 0.026f),
            new Vector4(0.83f, 0.815f, 0.17f, 0.024f),
            new Vector4(0.30f, 0.745f, 0.13f, 0.017f),
            new Vector4(0.62f, 0.700f, 0.16f, 0.014f)
        };

        private static Color AddClouds(Color color, float u, float v)
        {
            for (int i = 0; i < Clouds.Length; i++)
            {
                Vector4 cloud = Clouds[i];
                float dx = (u - cloud.x) / cloud.z;
                float dy = (v - cloud.y) / cloud.w;
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                if (distance > 1.6f)
                {
                    continue;
                }

                float alpha = SmoothStep(1.35f, 0.25f, distance) * 0.62f;
                float lit = Mathf.Clamp01((v - (cloud.y - cloud.w)) / (cloud.w * 2f));
                Color tone = Color.Lerp(CloudShade, CloudLit, lit);
                color = Color.Lerp(color, tone, alpha);
            }

            return color;
        }

        private static Color ShadeField(Color color, float u, float v, float horizon)
        {
            float depth = Mathf.Clamp01((horizon - v) / horizon);
            Color field = Color.Lerp(FieldFar, FieldNear, depth);

            // Furrows converge toward the vanishing point at the horizon.
            float spread = Mathf.Max(0.03f, depth * 1.05f);
            float lane = (u - 0.5f) / spread;
            float stripe = Mathf.Sin(lane * 8.5f + Mathf.Sin(lane * 1.7f) * 0.6f);
            field *= 1f + stripe * 0.075f * (1f - depth * 0.4f);

            // A warmer harvested strip on the left keeps the field from
            // reading as one flat green plane.
            float strip = SmoothStep(0.06f, 0.10f, u) * SmoothStep(0.34f, 0.30f, u);
            strip *= SmoothStep(0.505f, 0.50f, v);
            field = Color.Lerp(field, new Color(0.62f, 0.53f, 0.26f), strip * 0.75f);

            return Color.Lerp(color, field, SmoothStep(horizon, horizon - 0.035f, v));
        }

        private static Color ShadeFence(Color color, float u, float v)
        {
            if (v > 0.532f || v < 0.500f)
            {
                return color;
            }

            float post = Mathf.Repeat(u * 46f, 1f);
            bool isPost = post < 0.24f;
            bool isRail = v > 0.521f && v < 0.526f;

            if (isPost || isRail)
            {
                float fade = SmoothStep(0.50f, 0.53f, v);
                return Color.Lerp(color, new Color(0.20f, 0.16f, 0.12f), 0.85f * fade);
            }

            return color;
        }

        private static Color ShadeBarn(Color color, float u, float v)
        {
            const float left = 0.300f;
            const float right = 0.400f;
            const float baseY = 0.508f;
            const float wallTop = 0.556f;
            const float ridge = 0.594f;

            if (u < left || u > right || v < baseY || v > ridge)
            {
                return color;
            }

            float center = (left + right) * 0.5f;
            float halfWidth = (right - left) * 0.5f;
            float offset = Mathf.Abs(u - center) / halfWidth;

            // Gable roof: a solid triangle above the wall line.
            if (v > wallTop)
            {
                float roofY = wallTop + (ridge - wallTop) * (1f - offset);
                if (v <= roofY)
                {
                    Color roof = Color.Lerp(BarnLit, BarnRoof, offset * 0.7f);
                    return Color.Lerp(color, roof, 0.97f);
                }

                return color;
            }

            Color body = Color.Lerp(BarnLit, BarnBody, offset * 0.85f);
            color = Color.Lerp(color, body, 0.97f);

            // Lit window strip and a warm door.
            if (v > 0.538f && v < 0.547f && offset < 0.6f)
            {
                color = Color.Lerp(color, new Color(0.98f, 0.80f, 0.44f), 0.6f);
            }

            if (u > center - 0.012f && u < center + 0.012f && v < 0.533f)
            {
                color = Color.Lerp(color, new Color(0.74f, 0.46f, 0.24f), 0.85f);
            }

            return color;
        }

        private static Color ShadeSilo(Color color, float u, float v)
        {
            const float left = 0.416f;
            const float right = 0.442f;
            const float baseY = 0.508f;
            const float topY = 0.576f;
            const float dome = 0.014f;

            if (u < left || u > right || v < baseY || v > topY + dome)
            {
                return color;
            }

            float t = (u - left) / (right - left);
            Color body = Color.Lerp(SiloShade, SiloBody, 0.25f + 0.75f * t);

            if (v > topY)
            {
                float cap = 1f - Mathf.Abs(t - 0.5f) * 2f;
                if (v > topY + dome * cap)
                {
                    return color;
                }

                body = Color.Lerp(body, BarnRoof, 0.6f);
            }

            // Ring seams give the cylinder a sense of volume.
            float seam = Mathf.Repeat((v - baseY) / (topY - baseY) * 7f, 1f);
            body *= 1f - 0.06f * SmoothStep(0.9f, 1f, seam);

            return Color.Lerp(color, body, 0.96f);
        }

        private static Color ShadeTrees(Color color, float u, float v)
        {
            // Two clumps: one at the left edge, one at the right horizon.
            color = Tree(color, u, v, 0.325f, 0.545f, 0.026f, 0.034f);
            color = Tree(color, u, v, 0.368f, 0.536f, 0.019f, 0.026f);
            color = Tree(color, u, v, 0.905f, 0.548f, 0.030f, 0.038f);
            color = Tree(color, u, v, 0.952f, 0.538f, 0.021f, 0.028f);
            return color;
        }

        private static Color Tree(
            Color color,
            float u,
            float v,
            float cx,
            float cy,
            float rx,
            float ry)
        {
            float dx = (u - cx) / rx;
            float dy = (v - cy) / ry;
            float distance = Mathf.Sqrt(dx * dx + dy * dy);

            // Slightly ragged crown so the trees do not read as plain discs.
            distance += Mathf.Sin(u * 90f + v * 60f) * 0.10f;

            if (distance > 1f)
            {
                if (v < cy && v > cy - ry * 1.6f && Mathf.Abs(u - cx) < rx * 0.16f)
                {
                    return Color.Lerp(color, new Color(0.20f, 0.14f, 0.10f), 0.9f);
                }

                return color;
            }

            Color crown = Color.Lerp(TreeDark, TreeLit, Mathf.Clamp01((v - (cy - ry)) / (ry * 2f)));
            return Color.Lerp(color, crown, 0.95f);
        }

        private static Color ShadeTractor(Color color, float u, float v)
        {
            const float cx = 0.640f;
            const float cy = 0.330f;
            const float scale = 0.038f;

            float dx = (u - cx) / scale;
            float dy = (v - cy) / scale;

            if (dx < -2.4f || dx > 2.4f || dy < -2.0f || dy > 2.4f)
            {
                return color;
            }

            Color paint = new Color(0.74f, 0.26f, 0.17f);
            Color dark = new Color(0.10f, 0.12f, 0.11f);
            Color glass = new Color(0.55f, 0.68f, 0.70f);

            // Chassis.
            if (dx > -1.8f && dx < 1.8f && dy > -0.55f && dy < 0.05f)
            {
                return Color.Lerp(color, dark, 0.92f);
            }

            // Rear body and bonnet.
            if (dx > -1.8f && dx < 0.55f && dy > -0.05f && dy < 0.85f)
            {
                return Color.Lerp(color, paint, 0.95f);
            }

            if (dx > 0.55f && dx < 1.9f && dy > -0.05f && dy < 0.45f)
            {
                return Color.Lerp(color, Color.Lerp(paint, dark, 0.25f), 0.95f);
            }

            // Cab with a window.
            if (dx > -1.5f && dx < -0.1f && dy > 0.85f && dy < 1.9f)
            {
                if (dx > -1.35f && dx < -0.25f && dy > 1.0f && dy < 1.75f)
                {
                    return Color.Lerp(color, glass, 0.8f);
                }

                return Color.Lerp(color, paint, 0.9f);
            }

            // Exhaust pipe.
            if (dx > 0.6f && dx < 0.85f && dy > 0.45f && dy < 1.35f)
            {
                return Color.Lerp(color, dark, 0.9f);
            }

            // Rear wheel with a hub, front wheel smaller.
            if (InCircle(dx, dy, -1.05f, -0.75f, 1.05f))
            {
                if (InCircle(dx, dy, -1.05f, -0.75f, 0.38f))
                {
                    return Color.Lerp(color, new Color(0.62f, 0.62f, 0.58f), 0.85f);
                }

                return Color.Lerp(color, dark, 0.95f);
            }

            if (InCircle(dx, dy, 1.15f, -0.72f, 0.68f))
            {
                if (InCircle(dx, dy, 1.15f, -0.72f, 0.24f))
                {
                    return Color.Lerp(color, new Color(0.62f, 0.62f, 0.58f), 0.85f);
                }

                return Color.Lerp(color, dark, 0.95f);
            }

            return color;
        }

        private static bool InCircle(float x, float y, float cx, float cy, float radius)
        {
            float dx = x - cx;
            float dy = y - cy;
            return dx * dx + dy * dy < radius * radius;
        }

        private static float SmoothStep(float from, float to, float value)
        {
            float t = Mathf.Clamp01((value - from) / (to - from));
            return t * t * (3f - 2f * t);
        }
    }
}
