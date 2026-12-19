using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Farm3D.Vehicles
{
    /// <summary>
    /// Distance LOD for a delivered machine or implement. The body renderer
    /// stays visible at every distance; small wheel/spoke/lamp details and
    /// shadow casting switch off once the camera is far away. The component
    /// only changes Renderer.enabled and shadow modes, never transforms or
    /// colliders, so driving physics, wheel rigs and smoke checks are intact.
    /// </summary>
    public sealed class VehicleRenderLod : MonoBehaviour
    {
        public struct LodStats
        {
            public float Distance;
            public int Renderers;
            public int Details;
            public bool DetailsVisible;
            public bool ShadowsCast;
        }

        public float MaxDetailDistance = 95f;
        public float MaxShadowDistance = 65f;
        public float RefreshInterval = 0.2f;

        private Renderer[] _renderers;
        private bool[] _details;
        private ShadowCastingMode[] _originalShadows;
        private int _detailCount;
        private float _timer;

        public LodStats LastStats { get; private set; }

        public static VehicleRenderLod Attach(GameObject root)
        {
            if (root == null)
            {
                return null;
            }

            VehicleRenderLod lod = root.GetComponent<VehicleRenderLod>();
            if (lod == null)
            {
                lod = root.AddComponent<VehicleRenderLod>();
            }

            // Re-attaching after the combine header and auger are added lets
            // the LOD include every renderer of the finished machine.
            lod.RefreshCache();
            return lod;
        }

        /// <summary>Recaptures all current renderers and their original shadow modes.</summary>
        public void RefreshCache()
        {
            CacheRenderers(true);
        }

        private void OnEnable()
        {
            CacheRenderers();
            Restore();
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            _timer -= Time.unscaledDeltaTime;
            if (_timer > 0f)
            {
                return;
            }

            _timer = Mathf.Max(0.05f, RefreshInterval);
            LastStats = MeasureForCamera(Camera.main);
        }

        public LodStats MeasureForCamera(Camera camera)
        {
            CacheRenderers();
            if (_renderers == null || _renderers.Length == 0)
            {
                LastStats = default;
                return LastStats;
            }

            if (camera == null)
            {
                Restore();
                LastStats = new LodStats
                {
                    Renderers = _renderers.Length,
                    Details = _detailCount,
                    DetailsVisible = _detailCount > 0,
                    ShadowsCast = true
                };
                return LastStats;
            }

            float distance = Vector3.Distance(camera.transform.position, transform.position);
            bool detailsVisible = distance <= MaxDetailDistance;
            bool shadowsCast = distance <= MaxShadowDistance;

            for (int i = 0; i < _renderers.Length; i++)
            {
                Renderer renderer = _renderers[i];
                if (renderer == null)
                {
                    continue;
                }

                renderer.shadowCastingMode = shadowsCast
                    ? _originalShadows[i]
                    : ShadowCastingMode.Off;
                if (_details[i])
                {
                    renderer.enabled = detailsVisible;
                }
            }

            LastStats = new LodStats
            {
                Distance = distance,
                Renderers = _renderers.Length,
                Details = _detailCount,
                DetailsVisible = detailsVisible,
                ShadowsCast = shadowsCast
            };
            return LastStats;
        }

        public void Restore()
        {
            CacheRenderers();
            if (_renderers == null)
            {
                return;
            }

            for (int i = 0; i < _renderers.Length; i++)
            {
                Renderer renderer = _renderers[i];
                if (renderer == null)
                {
                    continue;
                }

                renderer.enabled = true;
                renderer.shadowCastingMode = _originalShadows != null
                    ? _originalShadows[i]
                    : ShadowCastingMode.On;
            }
        }

        private void CacheRenderers(bool force = false)
        {
            if (!force && _renderers != null && _renderers.Length > 0)
            {
                return;
            }

            _renderers = GetComponentsInChildren<Renderer>(true);
            _details = new bool[_renderers.Length];
            _originalShadows = new ShadowCastingMode[_renderers.Length];
            _detailCount = 0;

            for (int i = 0; i < _renderers.Length; i++)
            {
                Renderer renderer = _renderers[i];
                if (renderer == null)
                {
                    continue;
                }

                _originalShadows[i] = renderer.shadowCastingMode;
                _details[i] = IsDetailRenderer(renderer);
                if (_details[i])
                {
                    _detailCount++;
                }
            }
        }

        private static bool IsDetailRenderer(Renderer renderer)
        {
            Transform current = renderer.transform;
            for (int depth = 0; depth < 3 && current != null; depth++)
            {
                string name = current.name;
                if (ContainsToken(name, "wheel")
                    || ContainsToken(name, "tire")
                    || ContainsToken(name, "spoke")
                    || ContainsToken(name, "hub")
                    || ContainsToken(name, "lamp")
                    || ContainsToken(name, "headlight")
                    || ContainsToken(name, "mirror")
                    || ContainsToken(name, "beacon"))
                {
                    return true;
                }

                current = current.parent;
            }

            return false;
        }

        private static bool ContainsToken(string value, string token)
        {
            return !string.IsNullOrEmpty(value)
                   && value.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
