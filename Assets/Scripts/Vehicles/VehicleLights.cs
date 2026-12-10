using Farm3D.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Farm3D.Vehicles
{
    /// <summary>
    /// Two headlights on a machine that switch on automatically when the sun
    /// goes down. The lamps are placed from the mesh vertices instead of the
    /// bounding box: the box includes mirrors and antennas, which used to push
    /// the light cones several metres ahead of the actual nose. The lamps cast
    /// soft shadows so fences, bales and other machines block the beam at
    /// night instead of the light passing through them.
    /// </summary>
    public sealed class VehicleLights : MonoBehaviour
    {
        private const float SwitchOnDaylight = 0.34f;
        private const float SwitchOffDaylight = 0.42f;
        // The lamps sit about 0.8 m above the ground. A shallow beam would
        // only touch the road 10 m ahead, so the pool of light would start
        // far away from the machine. 17 degrees lands the centre of the cone
        // roughly 2.5 m in front of the bumper and the wide cone fills the
        // strip between the lamps and that point.
        private const float BeamPitch = 17f;
        // The shadow map would let the machine's own nose block the beam if
        // the lamp sat on or inside the front face; the cone apex therefore
        // sits just ahead of the measured nose.
        private const float BeamOutset = 0.15f;

        private Light[] _headlights;
        private bool _on;

        public bool IsOn => _on;

        /// <summary>
        /// Builds headlights from the model geometry: they sit at the front
        /// corners of the machine, slightly above the middle of the nose.
        /// </summary>
        public static VehicleLights Attach(VehicleController vehicle, GameObject visual)
        {
            if (vehicle == null)
            {
                return null;
            }

            var component = vehicle.gameObject.AddComponent<VehicleLights>();
            component.Build(visual);
            return component;
        }

        private void Build(GameObject visual)
        {
            if (!TryMeasureNose(visual, out float front, out float halfWidth, out float height))
            {
                Bounds bounds = visual != null
                    ? ModelLibrary.CalculateBounds(visual)
                    : new Bounds(new Vector3(0f, 1f, 1.5f), new Vector3(1.8f, 1.6f, 3f));
                Vector3 center = transform.InverseTransformPoint(bounds.center);
                halfWidth = Mathf.Clamp(bounds.size.x * 0.34f, 0.3f, 1.5f);
                front = center.z + bounds.size.z * 0.46f;
                height = Mathf.Max(0.6f, center.y + bounds.size.y * 0.18f);
            }

            _headlights = new Light[2];
            for (int i = 0; i < _headlights.Length; i++)
            {
                var lightGo = new GameObject(i == 0 ? "Headlight Left" : "Headlight Right");
                lightGo.transform.SetParent(transform, false);
                lightGo.transform.localPosition = new Vector3(
                    i == 0 ? -halfWidth : halfWidth,
                    height,
                    front);
                // Aim slightly down so the pool of light lands on the road
                // ahead instead of shining at the horizon.
                lightGo.transform.localRotation = Quaternion.Euler(BeamPitch, 0f, 0f);

                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Spot;
                light.color = new Color(1f, 0.94f, 0.78f);
                light.intensity = 4.2f;
                light.range = 24f;
                // Wide cone: the near half of the beam still reaches the
                // ground right in front of the bumper, so the pool of light
                // starts at the lamps instead of floating metres ahead.
                light.spotAngle = 82f;
                light.innerSpotAngle = 46f;
                // Night shadows: barriers, bales and machines caught in the
                // beam must throw a shadow on the ground, otherwise the pool
                // of light looks painted on. A medium-resolution soft map is
                // enough for the low-poly world and keeps four lamps cheap.
                light.shadows = LightShadows.Soft;
                light.shadowStrength = 0.85f;
                light.shadowBias = 0.05f;
                light.shadowNormalBias = 0.35f;
                light.shadowNearPlane = 0.25f;
                light.shadowResolution = LightShadowResolution.Medium;
                light.renderMode = LightRenderMode.ForcePixel;
                light.enabled = false;

                _headlights[i] = light;
            }
        }

        /// <summary>
        /// Measures the front of the machine from mesh vertices. The nose is
        /// the 99.5th percentile of Z (so a single stray vertex cannot stretch
        /// it), the lamp height is taken from the central part of the nose.
        /// </summary>
        private bool TryMeasureNose(
            GameObject visual,
            out float front,
            out float halfWidth,
            out float height)
        {
            front = 0f;
            halfWidth = 0f;
            height = 0f;

            if (visual == null)
            {
                return false;
            }

            var vertices = new System.Collections.Generic.List<Vector3>(1024);
            foreach (MeshFilter filter in visual.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null)
                {
                    continue;
                }

                Vector3[] points = filter.sharedMesh.vertices;
                for (int i = 0; i < points.Length; i++)
                {
                    vertices.Add(transform.InverseTransformPoint(
                        filter.transform.TransformPoint(points[i])));
                }
            }

            foreach (SkinnedMeshRenderer skinned in visual.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (skinned.sharedMesh == null)
                {
                    continue;
                }

                Vector3[] points = skinned.sharedMesh.vertices;
                for (int i = 0; i < points.Length; i++)
                {
                    vertices.Add(transform.InverseTransformPoint(
                        skinned.transform.TransformPoint(points[i])));
                }
            }

            if (vertices.Count < 24)
            {
                return false;
            }

            var zs = new float[vertices.Count];
            for (int i = 0; i < vertices.Count; i++)
            {
                zs[i] = vertices[i].z;
            }

            System.Array.Sort(zs);
            float maxZ = zs[PercentileIndex(zs.Length, 0.995f)];
            float minZ = zs[PercentileIndex(zs.Length, 0.005f)];
            float depth = maxZ - minZ;
            if (depth < 0.6f)
            {
                return false;
            }

            float noseStart = maxZ - Mathf.Max(0.15f, depth * 0.2f);
            var absX = new System.Collections.Generic.List<float>(vertices.Count);
            for (int i = 0; i < vertices.Count; i++)
            {
                if (vertices[i].z >= noseStart)
                {
                    absX.Add(Mathf.Abs(vertices[i].x));
                }
            }

            if (absX.Count < 4)
            {
                return false;
            }

            absX.Sort();
            halfWidth = Mathf.Clamp(
                absX[PercentileIndex(absX.Count, 0.9f)] * 0.72f,
                0.3f,
                1.5f);

            // Lamp height: central strip of the nose, above the bumper.
            float coreStart = maxZ - Mathf.Max(0.1f, depth * 0.16f);
            var ys = new System.Collections.Generic.List<float>(vertices.Count);
            for (int i = 0; i < vertices.Count; i++)
            {
                Vector3 v = vertices[i];
                if (v.z >= coreStart && Mathf.Abs(v.x) <= halfWidth * 0.8f)
                {
                    ys.Add(v.y);
                }
            }

            if (ys.Count < 4)
            {
                return false;
            }

            ys.Sort();
            height = Mathf.Clamp(ys[PercentileIndex(ys.Count, 0.7f)], 0.45f, 2.8f);
            front = maxZ + BeamOutset;
            return true;
        }

        private static int PercentileIndex(int count, float percentile)
        {
            return Mathf.Clamp(Mathf.RoundToInt((count - 1) * percentile), 0, count - 1);
        }

        /// <summary>Local lamp position and aim, used by the batchmode smoke test.</summary>
        public bool TryGetBeam(int index, out Vector3 localPosition, out Vector3 forward)
        {
            localPosition = Vector3.zero;
            forward = Vector3.forward;

            if (_headlights == null || index < 0 || index >= _headlights.Length || _headlights[index] == null)
            {
                return false;
            }

            Transform lamp = _headlights[index].transform;
            localPosition = lamp.localPosition;
            forward = lamp.localRotation * Vector3.forward;
            return true;
        }

        private void Update()
        {
            if (_headlights == null || _headlights.Length == 0)
            {
                return;
            }

            float daylight = Game.Context?.Environment != null
                ? Game.Context.Environment.Daylight01
                : 1f;

            EvaluateDaylight(daylight);
        }

        /// <summary>
        /// Applies the night switch for a given daylight value (0 = midnight,
        /// 1 = noon). Split out of Update so the batchmode smoke test can walk
        /// the machine through a day without waiting for frame updates.
        /// </summary>
        public void EvaluateDaylight(float daylight)
        {
            bool shouldBeOn = _on
                ? daylight < SwitchOffDaylight
                : daylight < SwitchOnDaylight;

            if (shouldBeOn == _on)
            {
                return;
            }

            Apply(shouldBeOn);
        }

        private void Apply(bool on)
        {
            _on = on;
            if (_headlights == null)
            {
                return;
            }

            for (int i = 0; i < _headlights.Length; i++)
            {
                if (_headlights[i] != null)
                {
                    _headlights[i].enabled = on;
                }
            }
        }

        /// <summary>Public switch for smoke tests and manual overrides.</summary>
        public void SetOn(bool on)
        {
            Apply(on);
        }
    }
}
