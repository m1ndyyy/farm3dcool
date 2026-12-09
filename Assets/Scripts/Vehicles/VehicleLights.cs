using Farm3D.Core;
using UnityEngine;

namespace Farm3D.Vehicles
{
    /// <summary>
    /// Two headlights on a machine that switch on automatically when the sun
    /// goes down. Lights have no shadows and a short range so a handful of
    /// machines stay cheap in the built-in forward renderer.
    /// </summary>
    public sealed class VehicleLights : MonoBehaviour
    {
        private const float SwitchOnDaylight = 0.34f;
        private const float SwitchOffDaylight = 0.42f;

        private Light[] _headlights;
        private bool _on;

        public bool IsOn => _on;

        /// <summary>
        /// Builds headlights from the model bounds: they sit at the front
        /// corners of the machine, slightly above the middle of the body.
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
            Bounds bounds;
            if (visual != null)
            {
                bounds = ModelLibrary.CalculateBounds(visual);
            }
            else
            {
                bounds = new Bounds(new Vector3(0f, 1f, 1.5f), new Vector3(1.8f, 1.6f, 3f));
            }

            Vector3 center = transform.InverseTransformPoint(bounds.center);
            float halfWidth = bounds.size.x * 0.34f;
            float front = center.z + bounds.size.z * 0.46f;
            float height = Mathf.Max(0.6f, center.y + bounds.size.y * 0.18f);

            _headlights = new Light[2];
            for (int i = 0; i < _headlights.Length; i++)
            {
                var lightGo = new GameObject(i == 0 ? "Headlight Left" : "Headlight Right");
                lightGo.transform.SetParent(transform, false);
                lightGo.transform.localPosition = new Vector3(
                    i == 0 ? -halfWidth : halfWidth,
                    height,
                    front);

                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Spot;
                light.color = new Color(1f, 0.94f, 0.78f);
                light.intensity = 3.2f;
                light.range = 26f;
                light.spotAngle = 62f;
                light.innerSpotAngle = 34f;
                light.shadows = LightShadows.None;
                light.renderMode = LightRenderMode.ForcePixel;
                light.enabled = false;

                _headlights[i] = light;
            }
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
