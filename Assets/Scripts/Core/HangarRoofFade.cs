using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Farm3D.Core
{
    /// <summary>
    /// Hides a hangar roof while the camera is centred inside the bay, so a
    /// machine parked indoors stays visible from the top-down farm camera.
    /// The roof keeps its collider and its shadows: only the renderer fades,
    /// and only the bay that is currently in view is affected.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HangarRoofFade : MonoBehaviour
    {
        /// <summary>Alpha of a roof the player is standing under.</summary>
        public const float HiddenAlpha = 0.14f;

        private const float FadeSpeed = 2.6f;

        // Names that mark a roof part inside a hangar hierarchy.
        private static readonly string[] RoofNames =
        {
            "roof",
            "ceiling",
            "крыш",
            "потолок"
        };

        [SerializeField] private Renderer[] _roofs;
        [SerializeField] private Vector3 _zoneCenter;
        [SerializeField] private Vector3 _zoneSize;
        [SerializeField] private float _padding = 1.2f;

        private Material[] _solid;
        private Material[] _faded;
        private float _alpha = 1f;
        private bool _hidden;

        /// <summary>Current opacity of the roof: 1 is solid, 0 is invisible.</summary>
        public float Alpha => _alpha;

        /// <summary>True while the roof is rendered through the faded material.</summary>
        public bool IsHidden => _hidden;

        /// <summary>
        /// Explicit setup used by the shop builder: one roof renderer and the
        /// bay volume in the hangar's local space.
        /// </summary>
        public void Configure(Renderer roof, Vector3 zoneCenter, Vector3 zoneSize)
        {
            Configure(roof != null ? new[] { roof } : null, zoneCenter, zoneSize);
        }

        /// <summary>
        /// Same as the single-renderer overload, for a canopy made of a roof
        /// slab plus a trim beam. Both parts fade together.
        /// </summary>
        public void Configure(Renderer[] roofs, Vector3 zoneCenter, Vector3 zoneSize)
        {
            _roofs = roofs;
            _zoneCenter = zoneCenter;
            _zoneSize = zoneSize;
            CacheMaterials();
        }

        private void Awake()
        {
            if (_roofs == null || _roofs.Length == 0)
            {
                _roofs = FindRoofs();
            }

            if (_zoneSize.sqrMagnitude < 0.001f)
            {
                MeasureZone();
            }

            CacheMaterials();
        }

        /// <summary>
        /// Adds the fade to every hangar and barn in the loaded scene that
        /// does not have it yet. Buildings are found by name, so sheds added
        /// by hand in the editor get the same behaviour as the shop hangars.
        /// Returns the number of attached components.
        /// </summary>
        public static int AttachToScene()
        {
            int attached = 0;
            Transform[] all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude);

            for (int i = 0; i < all.Length; i++)
            {
                Transform candidate = all[i];
                if (candidate == null || candidate.GetComponent<HangarRoofFade>() != null)
                {
                    continue;
                }

                string name = candidate.name.ToLowerInvariant();
                if (!name.Contains("hangar")
                    && !name.Contains("ангар")
                    && !name.Contains("barn")
                    && !name.Contains("сарай"))
                {
                    continue;
                }

                if (!HasRoofPart(candidate))
                {
                    continue;
                }

                candidate.gameObject.AddComponent<HangarRoofFade>();
                attached++;
            }

            return attached;
        }

        private static bool HasRoofPart(Transform root)
        {
            Renderer[] all = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < all.Length; i++)
            {
                string partName = all[i].gameObject.name.ToLowerInvariant();
                for (int n = 0; n < RoofNames.Length; n++)
                {
                    if (partName.Contains(RoofNames[n]))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private void Update()
        {
            if (_roofs == null || _roofs.Length == 0)
            {
                return;
            }

            Tick(Time.unscaledDeltaTime, ResolveFocus());
        }

        /// <summary>
        /// One simulation step towards the target state for the given camera
        /// focus. Exposed so the smoke test checks the fade without frames.
        /// </summary>
        public void Tick(float deltaTime, Vector3 focus)
        {
            float target = ContainsFocus(focus) ? HiddenAlpha : 1f;
            _alpha = Mathf.MoveTowards(_alpha, target, FadeSpeed * Mathf.Max(0f, deltaTime));
            Apply();
        }

        /// <summary>True when the focus point stands under this hangar roof.</summary>
        public bool ContainsFocus(Vector3 worldFocus)
        {
            if (_zoneSize.x <= 0f || _zoneSize.z <= 0f)
            {
                return false;
            }

            Vector3 local = transform.InverseTransformPoint(worldFocus);
            Vector3 offset = local - _zoneCenter;
            Vector3 half = _zoneSize * 0.5f;

            return Mathf.Abs(offset.x) <= half.x + _padding
                   && Mathf.Abs(offset.z) <= half.z + _padding
                   && offset.y <= half.y + 1f;
        }

        private static Vector3 ResolveFocus()
        {
            GameContext context = Game.Context;
            if (context != null)
            {
                if (context.Camera != null)
                {
                    return context.Camera.FocusPoint;
                }

                if (context.Player != null)
                {
                    return context.Player.transform.position;
                }
            }

            Camera camera = Camera.main;
            return camera != null ? camera.transform.position : Vector3.zero;
        }

        private Renderer[] FindRoofs()
        {
            var found = new List<Renderer>(2);
            Renderer[] all = GetComponentsInChildren<Renderer>(true);

            for (int i = 0; i < all.Length; i++)
            {
                string partName = all[i].gameObject.name.ToLowerInvariant();
                for (int n = 0; n < RoofNames.Length; n++)
                {
                    if (partName.Contains(RoofNames[n]))
                    {
                        found.Add(all[i]);
                        break;
                    }
                }
            }

            return found.Count > 0 ? found.ToArray() : null;
        }

        private void MeasureZone()
        {
            if (_roofs == null || _roofs.Length == 0)
            {
                _zoneSize = new Vector3(10f, 5f, 15f);
                _zoneCenter = new Vector3(0f, _zoneSize.y * 0.5f, 0f);
                return;
            }

            Bounds world = _roofs[0].bounds;
            for (int i = 1; i < _roofs.Length; i++)
            {
                if (_roofs[i] != null)
                {
                    world.Encapsulate(_roofs[i].bounds);
                }
            }

            Vector3 min = transform.InverseTransformPoint(world.min);
            Vector3 max = transform.InverseTransformPoint(world.max);
            _zoneCenter = (min + max) * 0.5f;
            _zoneSize = new Vector3(
                Mathf.Abs(max.x - min.x),
                Mathf.Abs(max.y - min.y),
                Mathf.Abs(max.z - min.z));
        }

        private void CacheMaterials()
        {
            if (_roofs == null || _roofs.Length == 0)
            {
                return;
            }

            _solid = new Material[_roofs.Length];
            _faded = new Material[_roofs.Length];

            for (int i = 0; i < _roofs.Length; i++)
            {
                Renderer roof = _roofs[i];
                if (roof == null || roof.sharedMaterial == null)
                {
                    continue;
                }

                _solid[i] = roof.sharedMaterial;
                _faded[i] = CreateFadedMaterial(roof.sharedMaterial);
            }
        }

        /// <summary>
        /// Copy of the solid roof material switched to the Standard shader's
        /// transparent mode. The original shared palette material stays intact.
        /// </summary>
        private static Material CreateFadedMaterial(Material source)
        {
            var material = new Material(source)
            {
                name = source.name + " (Faded)"
            };

            material.SetOverrideTag("RenderType", "Transparent");
            material.SetFloat("_Mode", 3f);
            material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.DisableKeyword("_ALPHATEST_ON");
            material.EnableKeyword("_ALPHABLEND_ON");
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            material.renderQueue = (int)RenderQueue.Transparent;

            Color color = material.color;
            color.a = 1f;
            material.color = color;
            return material;
        }

        private void Apply()
        {
            if (_roofs == null || _solid == null || _faded == null)
            {
                return;
            }

            bool wantFaded = _alpha < 0.999f;

            for (int i = 0; i < _roofs.Length; i++)
            {
                Renderer roof = _roofs[i];
                if (roof == null)
                {
                    continue;
                }

                if (wantFaded)
                {
                    if (_faded[i] == null)
                    {
                        continue;
                    }

                    if (roof.sharedMaterial != _faded[i])
                    {
                        roof.sharedMaterial = _faded[i];
                    }

                    Color color = _faded[i].color;
                    if (!Mathf.Approximately(color.a, _alpha))
                    {
                        color.a = _alpha;
                        _faded[i].color = color;
                    }
                }
                else if (_solid[i] != null && roof.sharedMaterial != _solid[i])
                {
                    roof.sharedMaterial = _solid[i];
                }
            }

            _hidden = wantFaded;
        }

        private void OnDestroy()
        {
            if (_faded == null)
            {
                return;
            }

            for (int i = 0; i < _faded.Length; i++)
            {
                if (_faded[i] != null)
                {
                    Destroy(_faded[i]);
                }
            }

            _faded = null;
        }
    }
}
