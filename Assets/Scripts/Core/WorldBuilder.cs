using UnityEngine;
using UnityEngine.Rendering;

namespace Farm3D.Core
{
    /// <summary>
    /// Builds the Stage 2 world: a large stylized ground plane, a road,
    /// a farmyard and a directional sun. Field meshes are created by FieldManager.
    /// </summary>
    public static class WorldBuilder
    {
        public static Transform Build(Transform parent)
        {
            var world = new GameObject("World").transform;
            world.SetParent(parent, false);

            // The ground is an island with a wavy coast, the sea around it and
            // an invisible wall that follows the shoreline. Everything else is
            // placed on top of it, so the island goes first.
            IslandBuilder.Build(world);
            BuildRoads(world);
            BuildYard(world);
            FarmsteadBuilder.Build(world);
            ShopArea.Build(world);
            NatureBuilder.Build(world);
            BuildSun(world);
            ConfigureEnvironment();

            return world;
        }

        private static void BuildRoads(Transform world)
        {
            // Flat low-poly slabs instead of scaled primitive cubes. The
            // bounds and heights stay identical so vehicles and save data do
            // not notice the change.
            GameObject road = LowPolyProps.SpawnModel(
                world,
                "Road",
                LowPolyProps.GetBox("Road", new Vector3(300f, 0.02f, 6f)),
                Palette.Dirt,
                false,
                false);
            road.transform.localPosition = new Vector3(0f, 0.01f, 25f);

            GameObject driveway = LowPolyProps.SpawnModel(
                world,
                "Driveway",
                LowPolyProps.GetBox("Driveway", new Vector3(6f, 0.02f, 110f)),
                Palette.Dirt,
                false,
                false);
            driveway.transform.localPosition = new Vector3(0f, 0.01f, -30f);
        }

        private static void BuildYard(Transform world)
        {
            GameObject yard = LowPolyProps.SpawnModel(
                world,
                "Yard",
                LowPolyProps.GetCylinder("Yard", 16f, 0.02f, 16),
                Palette.Dirt,
                false,
                false);
            yard.transform.localPosition = new Vector3(0f, 0.02f, -85f);
        }

        private static void BuildSun(Transform world)
        {
            var sun = new GameObject("Sun");
            sun.transform.SetParent(world, false);
            sun.transform.rotation = Quaternion.Euler(50f, -35f, 0f);

            var light = sun.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.95f, 0.84f);
            light.intensity = 1.15f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.72f;

            RenderSettings.sun = light;
        }

        private static void ConfigureEnvironment()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.68f, 0.82f);
            RenderSettings.ambientEquatorColor = new Color(0.42f, 0.48f, 0.38f);
            RenderSettings.ambientGroundColor = new Color(0.20f, 0.22f, 0.18f);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.62f, 0.76f, 0.88f);
            RenderSettings.fogStartDistance = 120f;
            RenderSettings.fogEndDistance = 320f;
        }
    }
}
