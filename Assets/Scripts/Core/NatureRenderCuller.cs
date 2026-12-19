using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Farm3D.Core
{
    /// <summary>
    /// Distance/frustum culling and smooth distance fade for the batched
    /// nature chunks. The batches are merged per 48 m chunk, so toggling one
    /// renderer switches a whole group of trees or rocks at once. Instead of
    /// an abrupt pop at the distance limit, a chunk fades out over the last
    /// FadeDistance meters using a per-chunk transparent material copy and a
    /// MaterialPropertyBlock alpha, then disables itself at MaxDistance.
    /// The component saves cache and re-evaluates every frame in play mode so
    /// panning/zooming never leaves chunks waiting for a refresh tick.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class NatureRenderCuller : MonoBehaviour
    {
        public struct CullStats
        {
            public int Total;
            public int Visible;
            public int Culled;
            public int DistanceCulled;
            public int FrustumCulled;
            public int Faded;
        }

        public float MaxDistance = 210f;
        public float FadeDistance = 35f;

        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private Renderer[] _renderers;
        private Material[] _originalMaterials;
        private ShadowCastingMode[] _originalShadows;
        private Color[] _baseColors;
        private MaterialPropertyBlock[] _blocks;
        private bool[] _faded;
        private Plane[] _planes;

        private readonly Dictionary<Material, Material> _fadeMaterials =
            new Dictionary<Material, Material>();
        private readonly List<Material> _ownedFadeMaterials = new List<Material>();

        public CullStats LastStats { get; private set; }
        public int RendererCount => _renderers != null ? _renderers.Length : 0;

        private void Awake()
        {
            CacheRenderers();
        }

        private void OnEnable()
        {
            CacheRenderers();
            SetAllVisible();
        }

        private void OnDisable()
        {
            SetAllVisible();
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _ownedFadeMaterials.Count; i++)
            {
                RuntimeUtility.Destroy(_ownedFadeMaterials[i]);
            }

            _ownedFadeMaterials.Clear();
            _fadeMaterials.Clear();
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            LastStats = MeasureForCamera(Camera.main);
        }

        /// <summary>
        /// Applies culling and fade for one camera and returns the counters the
        /// batchmode smoke test can inspect. Passing null restores every batch.
        /// </summary>
        public CullStats MeasureForCamera(Camera camera)
        {
            CacheRenderers();
            if (_renderers == null || _renderers.Length == 0)
            {
                LastStats = default;
                return LastStats;
            }

            if (camera == null)
            {
                SetAllVisible();
                LastStats = new CullStats
                {
                    Total = _renderers.Length,
                    Visible = _renderers.Length
                };
                return LastStats;
            }

            if (_planes == null)
            {
                _planes = new Plane[6];
            }

            GeometryUtility.CalculateFrustumPlanes(camera, _planes);
            Vector3 cameraPosition = camera.transform.position;
            float maxDistanceSq = MaxDistance * MaxDistance;
            float fadeStart = Mathf.Max(0f, MaxDistance - Mathf.Max(0f, FadeDistance));
            float fadeSpan = Mathf.Max(0.001f, MaxDistance - fadeStart);
            int visible = 0;
            int distanceCulled = 0;
            int frustumCulled = 0;
            int faded = 0;

            for (int i = 0; i < _renderers.Length; i++)
            {
                Renderer renderer = _renderers[i];
                if (renderer == null)
                {
                    continue;
                }

                Bounds bounds = renderer.bounds;
                float distanceSq = bounds.SqrDistance(cameraPosition);
                bool tooFar = distanceSq > maxDistanceSq;
                bool outsideFrustum = !GeometryUtility.TestPlanesAABB(_planes, bounds);

                if (tooFar)
                {
                    HideRenderer(i);
                    distanceCulled++;
                    continue;
                }

                if (outsideFrustum)
                {
                    HideRenderer(i);
                    frustumCulled++;
                    continue;
                }

                float distance = Mathf.Sqrt(distanceSq);
                if (distance > fadeStart)
                {
                    float t = Mathf.Clamp01((MaxDistance - distance) / fadeSpan);
                    float alpha = t * t * (3f - 2f * t);
                    if (alpha <= 0.01f)
                    {
                        HideRenderer(i);
                        distanceCulled++;
                        continue;
                    }

                    ApplyFade(i, alpha);
                    faded++;
                }
                else
                {
                    RestoreRenderer(i);
                }

                visible++;
            }

            LastStats = new CullStats
            {
                Total = _renderers.Length,
                Visible = visible,
                Culled = distanceCulled + frustumCulled,
                DistanceCulled = distanceCulled,
                FrustumCulled = frustumCulled,
                Faded = faded
            };
            return LastStats;
        }

        public void SetAllVisible()
        {
            CacheRenderers();
            if (_renderers == null)
            {
                return;
            }

            for (int i = 0; i < _renderers.Length; i++)
            {
                Renderer renderer = _renderers[i];
                RestoreRenderer(i);
                if (renderer != null)
                {
                    renderer.enabled = true;
                }
            }
        }

        private void CacheRenderers()
        {
            if (_renderers != null && _renderers.Length > 0)
            {
                return;
            }

            _renderers = GetComponentsInChildren<Renderer>(true);
            int count = _renderers.Length;
            _originalMaterials = new Material[count];
            _originalShadows = new ShadowCastingMode[count];
            _baseColors = new Color[count];
            _blocks = new MaterialPropertyBlock[count];
            _faded = new bool[count];

            for (int i = 0; i < count; i++)
            {
                Renderer renderer = _renderers[i];
                if (renderer == null)
                {
                    continue;
                }

                Material source = renderer.sharedMaterial;
                _originalMaterials[i] = source;
                _originalShadows[i] = renderer.shadowCastingMode;
                _baseColors[i] = source != null && source.HasProperty(ColorId)
                    ? source.color
                    : Color.white;
            }
        }

        private void HideRenderer(int index)
        {
            Renderer renderer = _renderers[index];
            if (renderer == null)
            {
                return;
            }

            RestoreRenderer(index);
            renderer.enabled = false;
        }

        private void RestoreRenderer(int index)
        {
            Renderer renderer = _renderers[index];
            if (renderer == null)
            {
                return;
            }

            if (_faded != null && _faded[index])
            {
                renderer.sharedMaterial = _originalMaterials[index];
                renderer.shadowCastingMode = _originalShadows[index];
                renderer.SetPropertyBlock(null);
                _faded[index] = false;
            }

            renderer.enabled = true;
        }

        private void ApplyFade(int index, float alpha)
        {
            Renderer renderer = _renderers[index];
            Material source = _originalMaterials[index];
            if (renderer == null || source == null)
            {
                if (renderer != null)
                {
                    renderer.enabled = true;
                }

                return;
            }

            if (_faded == null || !_faded[index])
            {
                Material fade = GetFadeMaterial(source);
                if (fade != null)
                {
                    renderer.sharedMaterial = fade;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    if (_faded != null)
                    {
                        _faded[index] = true;
                    }
                }
            }

            MaterialPropertyBlock block = _blocks[index];
            if (block == null)
            {
                block = new MaterialPropertyBlock();
                _blocks[index] = block;
            }

            Color color = _baseColors[index];
            color.a = Mathf.Clamp01(alpha);
            block.SetColor(ColorId, color);
            renderer.SetPropertyBlock(block);
            renderer.enabled = true;
        }

        private Material GetFadeMaterial(Material source)
        {
            if (_fadeMaterials.TryGetValue(source, out Material fade) && fade != null)
            {
                return fade;
            }

            fade = FadeMaterial.Create(source);
            if (fade == null)
            {
                return null;
            }

            fade.name = source.name + " (Fade)";
            _fadeMaterials[source] = fade;
            _ownedFadeMaterials.Add(fade);
            return fade;
        }
    }
}
