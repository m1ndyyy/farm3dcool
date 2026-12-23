using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Farm3D.Core
{
    /// <summary>
    /// Fades a whole building while it sits between the orthographic gameplay
    /// camera and the focus point, then restores the solid materials when the
    /// view clears. Hangar roofs keep their focused bay fade; this component
    /// covers the solid buildings: farm house, open barn, silos, the
    /// dealership office and the mill.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BuildingOcclusionFade : MonoBehaviour
    {
        public const float DefaultHiddenAlpha = HangarRoofFade.HiddenAlpha;

        private const float FadeSpeed = 2.6f;
        private const float HitMargin = 0.05f;

        [SerializeField] private Renderer[] _targets;
        [SerializeField] private float _hiddenAlpha = DefaultHiddenAlpha;

        private readonly List<Material> _owned = new List<Material>(8);
        private Material[][] _solid;
        private Material[][] _faded;
        private Bounds _worldBounds;
        private float _alpha = 1f;
        private bool _hidden;
        private bool _appliedFaded;
        private Camera _camera;

        public float Alpha => _alpha;
        public bool IsHidden => _hidden;
        public float HiddenAlpha => _hiddenAlpha;
        public Renderer[] Targets => _targets;
        public Bounds WorldBounds => _worldBounds;

        /// <summary>
        /// Adds occlusion fade to a building root, gathering every visible
        /// mesh renderer except world-space labels. Returns null when the
        /// root has nothing to fade or already uses the hangar roof fade.
        /// </summary>
        public static BuildingOcclusionFade AttachTo(GameObject root)
        {
            if (root == null)
            {
                return null;
            }

            BuildingOcclusionFade existing = root.GetComponent<BuildingOcclusionFade>();
            if (existing != null)
            {
                return existing;
            }

            if (root.GetComponent<HangarRoofFade>() != null)
            {
                return null;
            }

            Renderer[] targets = CollectRenderers(root.transform);
            if (targets.Length == 0)
            {
                return null;
            }

            var fade = root.AddComponent<BuildingOcclusionFade>();
            fade.Configure(targets, DefaultHiddenAlpha);
            return fade;
        }

        public void Configure(Renderer[] targets, float hiddenAlpha)
        {
            _targets = targets ?? new Renderer[0];
            _hiddenAlpha = Mathf.Clamp(hiddenAlpha, 0f, 0.9f);
            CacheMaterials();
            MeasureBounds();
        }

        private static Renderer[] CollectRenderers(Transform root)
        {
            var found = new List<Renderer>();
            Renderer[] all = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < all.Length; i++)
            {
                Renderer renderer = all[i];
                if (renderer == null
                    || renderer is ParticleSystemRenderer
                    || renderer is TrailRenderer
                    || renderer is LineRenderer)
                {
                    continue;
                }

                if (renderer.GetComponent<TMP_Text>() != null)
                {
                    continue;
                }

                Material[] materials = renderer.sharedMaterials;
                if (materials == null || materials.Length == 0)
                {
                    continue;
                }

                found.Add(renderer);
            }

            return found.ToArray();
        }

        private void Awake()
        {
            if (_targets == null || _targets.Length == 0)
            {
                _targets = CollectRenderers(transform);
            }

            CacheMaterials();
            MeasureBounds();
        }

        private void CacheMaterials()
        {
            DestroyOwnedMaterials();
            int count = _targets != null ? _targets.Length : 0;
            _solid = new Material[count][];
            _faded = new Material[count][];
            _appliedFaded = false;

            for (int i = 0; i < count; i++)
            {
                Renderer renderer = _targets[i];
                if (renderer == null)
                {
                    _solid[i] = new Material[0];
                    _faded[i] = new Material[0];
                    continue;
                }

                Material[] sources = renderer.sharedMaterials;
                if (sources == null)
                {
                    sources = new Material[0];
                }

                _solid[i] = (Material[])sources.Clone();
                var faded = new Material[sources.Length];
                for (int j = 0; j < sources.Length; j++)
                {
                    Material copy = FadeMaterial.CreateStructure(sources[j]);
                    if (copy != null)
                    {
                        _owned.Add(copy);
                    }

                    faded[j] = copy ?? sources[j];
                }

                _faded[i] = faded;
            }
        }

        private void MeasureBounds()
        {
            bool any = false;
            Bounds bounds = new Bounds(transform.position, Vector3.zero);
            int count = _targets != null ? _targets.Length : 0;
            for (int i = 0; i < count; i++)
            {
                Renderer renderer = _targets[i];
                if (renderer == null)
                {
                    continue;
                }

                if (!any)
                {
                    bounds = renderer.bounds;
                    any = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            _worldBounds = any ? bounds : new Bounds(transform.position, Vector3.zero);
        }

        private void LateUpdate()
        {
            if (_hiddenAlpha >= 0.999f)
            {
                return;
            }

            if (_camera == null)
            {
                _camera = Camera.main;
            }

            if (_camera == null)
            {
                return;
            }

            var context = Game.Context;
            var vehicle = context?.Vehicles?.ActiveVehicle;
            bool blocked;
            if (vehicle != null)
            {
                var body = vehicle.transform;
                var center = vehicle.BodyCenter;
                var size = vehicle.BodyHalfExtents * .85f;
                blocked = Covers(body.TransformPoint(center));
                // Catch the edges as well: a silo can cover half a tractor
                // without ever crossing the ray through its pivot.
                for (int i = 0; i < 4 && !blocked; i++)
                {
                    var offset = new Vector3((i & 1) == 0 ? -size.x : size.x,
                        0, (i & 2) == 0 ? -size.z : size.z);
                    blocked = Covers(body.TransformPoint(center + offset));
                }
            }
            else if (context?.Player != null)
            {
                var feet = context.Player.transform.position;
                blocked = Covers(feet + Vector3.up * .2f) || Covers(feet + Vector3.up * 1.55f);
            }
            else
            {
                blocked = context?.Camera != null && Covers(context.Camera.FocusPoint);
            }
            FadeTowards(blocked, Time.unscaledDeltaTime);
        }

        private bool Covers(Vector3 point)
        {
            // Orthographic sightlines remain parallel even while panning.
            var origin = _camera.transform.position;
            if (_camera.orthographic)
            {
                var forward = _camera.transform.forward;
                origin = point - forward * Vector3.Dot(point - origin, forward);
            }
            return BlocksView(origin, point);
        }

        /// <summary>
        /// One simulation step towards the target state for a camera ray from
        /// cameraPosition to focus. Exposed so the smoke test checks both the
        /// occlusion decision and the smooth alpha without frames.
        /// </summary>
        public void Tick(float deltaTime, Vector3 cameraPosition, Vector3 focus)
        {
            FadeTowards(BlocksView(cameraPosition, focus), deltaTime);
        }

        private void FadeTowards(bool blocked, float deltaTime)
        {
            float target = blocked ? _hiddenAlpha : 1f;
            if (_alpha == target) return;
            _alpha = Mathf.MoveTowards(_alpha, target, FadeSpeed * Mathf.Max(0f, deltaTime));
            Apply();
        }

        /// <summary>True when the building volume lies on the camera-to-focus segment.</summary>
        public bool BlocksView(Vector3 cameraPosition, Vector3 focus)
        {
            if (_worldBounds.size.sqrMagnitude < 0.0001f)
            {
                return false;
            }

            Vector3 delta = focus - cameraPosition;
            float distance = delta.magnitude;
            if (distance < 0.01f)
            {
                return false;
            }

            Vector3 direction = delta / distance;
            if (!RayHitsBounds(cameraPosition, direction, distance, _worldBounds, out float hit))
            {
                return false;
            }

            return hit > 0.01f && hit < distance - HitMargin;
        }

        private static bool RayHitsBounds(
            Vector3 origin,
            Vector3 direction,
            float maxDistance,
            Bounds bounds,
            out float enter)
        {
            enter = 0f;
            Vector3 min = bounds.min;
            Vector3 max = bounds.max;
            float tMin = 0f;
            float tMax = maxDistance;

            for (int axis = 0; axis < 3; axis++)
            {
                float start = origin[axis];
                float step = direction[axis];
                if (Mathf.Abs(step) < 0.000001f)
                {
                    if (start < min[axis] || start > max[axis])
                    {
                        return false;
                    }

                    continue;
                }

                float inverse = 1f / step;
                float t1 = (min[axis] - start) * inverse;
                float t2 = (max[axis] - start) * inverse;
                if (t1 > t2)
                {
                    float swap = t1;
                    t1 = t2;
                    t2 = swap;
                }

                tMin = Mathf.Max(tMin, t1);
                tMax = Mathf.Min(tMax, t2);
                if (tMin > tMax)
                {
                    return false;
                }
            }

            enter = tMin;
            return tMax >= 0f;
        }

        private void Apply()
        {
            if (_targets == null || _solid == null || _faded == null)
            {
                return;
            }

            bool wantFaded = _alpha < 0.999f;
            if (wantFaded != _appliedFaded)
            {
                for (int i = 0; i < _targets.Length; i++)
                {
                    Renderer renderer = _targets[i];
                    if (renderer == null)
                    {
                        continue;
                    }

                    Material[] materials = wantFaded ? _faded[i] : _solid[i];
                    if (materials != null && materials.Length > 0)
                    {
                        renderer.sharedMaterials = materials;
                    }
                }

                _appliedFaded = wantFaded;
            }

            if (!wantFaded)
            {
                _hidden = false;
                return;
            }

            for (int i = 0; i < _targets.Length; i++)
            {
                Material[] faded = _faded[i];
                Material[] solid = _solid[i];
                if (faded == null || solid == null)
                {
                    continue;
                }

                for (int j = 0; j < faded.Length; j++)
                {
                    if (faded[j] != null && faded[j] != solid[j])
                    {
                        FadeMaterial.SetAlpha(faded[j], _alpha);
                    }
                }
            }

            _hidden = true;
        }

        private void DestroyOwnedMaterials()
        {
            for (int i = 0; i < _owned.Count; i++)
            {
                Material material = _owned[i];
                if (material == null)
                {
                    continue;
                }

                if (Application.isPlaying)
                {
                    Destroy(material);
                }
                else
                {
                    DestroyImmediate(material);
                }
            }

            _owned.Clear();
        }

        private void OnDestroy()
        {
            DestroyOwnedMaterials();
        }
    }
}
