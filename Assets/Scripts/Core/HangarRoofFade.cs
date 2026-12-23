using System.Collections.Generic;
using UnityEngine;

namespace Farm3D.Core
{
    /// <summary>
    /// Fades the roof above the player or active machine without changing
    /// its collider or relying on transparent shader variants in the player.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HangarRoofFade : MonoBehaviour
    {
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

        public const float HiddenAlpha = .14f;
        public float Alpha { get; private set; } = 1f;
        public bool IsHidden => Alpha < 1f;
        private Material[][] _solid;
        private Material[][] _transparent;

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
            ReleaseMaterials();
            _roofs = roofs;
            _zoneCenter = zoneCenter;
            _zoneSize = zoneSize;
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
                if (candidate == null
                    || candidate.GetComponent<HangarRoofFade>() != null
                    || candidate.GetComponent<BuildingOcclusionFade>() != null)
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

            UpdateVisibility(ResolveFocus(), Time.unscaledDeltaTime);
        }

        public void UpdateVisibility(Vector3 focus, float seconds = 1f)
        {
            float target = ContainsFocus(focus) ? HiddenAlpha : 1f;
            if (Alpha == target || _roofs == null) return;
            if (_solid == null) CacheMaterials();
            bool wasHidden = IsHidden;
            Alpha = Mathf.MoveTowards(Alpha, target, 2.6f * Mathf.Max(0, seconds));
            for (int i = 0; i < _roofs.Length; i++)
            {
                if (_roofs[i] == null || _transparent[i] == null) continue;
                if (wasHidden != IsHidden)
                    _roofs[i].sharedMaterials = IsHidden ? _transparent[i] : _solid[i];
                if (IsHidden)
                    foreach (var material in _transparent[i]) FadeMaterial.SetAlpha(material, Alpha);
            }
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
                if (context.Vehicles != null && context.Vehicles.ActiveVehicle != null)
                {
                    return context.Vehicles.ActiveVehicle.transform.position;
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
            _solid = new Material[_roofs.Length][];
            _transparent = new Material[_roofs.Length][];
            for (int i = 0; i < _roofs.Length; i++)
            {
                if (_roofs[i] == null) continue;
                _solid[i] = _roofs[i].sharedMaterials;
                _transparent[i] = new Material[_solid[i].Length];
                for (int j = 0; j < _solid[i].Length; j++)
                {
                    _transparent[i][j] = FadeMaterial.CreateStructure(_solid[i][j]);
                }
            }
        }

        private void ReleaseMaterials()
        {
            if (_transparent == null) return;
            for (int i = 0; i < _transparent.Length; i++)
            {
                if (_transparent[i] == null) continue;
                if (_roofs[i] != null && IsHidden) _roofs[i].sharedMaterials = _solid[i];
                foreach (var material in _transparent[i]) RuntimeUtility.Destroy(material);
            }
            _solid = _transparent = null;
            Alpha = 1f;
        }

        private void OnDisable() => ReleaseMaterials();
        private void OnDestroy() => ReleaseMaterials();
    }
}
