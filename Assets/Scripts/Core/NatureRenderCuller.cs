using UnityEngine;

namespace Farm3D.Core
{
    /// <summary>
    /// Distance/frustum culling for the batched nature chunks. The batches are
    /// already merged per 48 m chunk, but at the default camera distance most
    /// of the 176 renderers sit behind the camera or far outside the view. The
    /// component toggles Renderer.enabled (never the GameObject) so renderer
    /// counts and edit-mode snapshots stay unchanged.
    /// </summary>
    public sealed class NatureRenderCuller : MonoBehaviour
    {
        public struct CullStats
        {
            public int Total;
            public int Visible;
            public int Culled;
            public int DistanceCulled;
            public int FrustumCulled;
        }

        public float MaxDistance = 210f;
        public float RefreshInterval = 0.25f;

        private Renderer[] _renderers;
        private Plane[] _planes;
        private float _timer;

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

        /// <summary>
        /// Applies the cull state for one camera and returns the counters the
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
            int visible = 0;
            int distanceCulled = 0;
            int frustumCulled = 0;

            for (int i = 0; i < _renderers.Length; i++)
            {
                Renderer renderer = _renderers[i];
                if (renderer == null)
                {
                    continue;
                }

                Bounds bounds = renderer.bounds;
                bool tooFar = (bounds.center - cameraPosition).sqrMagnitude
                              > MaxDistance * MaxDistance;
                bool outsideFrustum = !GeometryUtility.TestPlanesAABB(_planes, bounds);
                bool show = !tooFar && !outsideFrustum;
                renderer.enabled = show;

                if (show)
                {
                    visible++;
                }
                else if (tooFar)
                {
                    distanceCulled++;
                }
                else
                {
                    frustumCulled++;
                }
            }

            LastStats = new CullStats
            {
                Total = _renderers.Length,
                Visible = visible,
                Culled = distanceCulled + frustumCulled,
                DistanceCulled = distanceCulled,
                FrustumCulled = frustumCulled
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
                if (_renderers[i] != null)
                {
                    _renderers[i].enabled = true;
                }
            }
        }

        private void CacheRenderers()
        {
            if (_renderers == null || _renderers.Length == 0)
            {
                _renderers = GetComponentsInChildren<Renderer>(true);
            }
        }
    }
}
