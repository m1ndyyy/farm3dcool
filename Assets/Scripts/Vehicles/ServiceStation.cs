using System.Collections.Generic;
using Farm3D.Core;
using Farm3D.Player;
using Farm3D.UI;
using UnityEngine;
using UnityEngine.Rendering;

namespace Farm3D.Vehicles
{
    /// <summary>
    /// Drive-in service station on the farmyard. Vehicles parked inside the
    /// yellow pad can be refuelled and repaired for money: X while driving
    /// performs the full service, X on foot opens the detailed station panel.
    /// </summary>
    public sealed class ServiceStation : MonoBehaviour
    {
        public const float ServiceRadius = 9f;
        private const float CanopyCutawayRadius = 6.6f;

        private static readonly Color SignColor = new Color(0.96f, 0.72f, 0.22f);

        private GameContext _context;
        private PlayerController _player;
        private GameObject _canopyRoof;
        private GameObject _canopyTrim;
        private readonly List<VehicleController> _nearby = new List<VehicleController>(4);

        public float Radius => ServiceRadius;
        public bool PlayerInRange { get; private set; }

        /// <summary>
        /// Motorised machines currently standing inside the station zone.
        /// Recomputed on access so the panel never shows a stale list.
        /// </summary>
        public IReadOnlyList<VehicleController> NearbyVehicles
        {
            get
            {
                RefreshNearby();
                return _nearby;
            }
        }

        public static ServiceStation Create(GameContext context, Vector3 position)
        {
            var go = new GameObject("Service Station");
            go.transform.SetParent(context.Root, false);
            go.transform.position = position;

            var station = go.AddComponent<ServiceStation>();
            station.Initialize(context);
            return station;
        }

        private void Initialize(GameContext context)
        {
            _context = context;
            _player = context.Player;
            BuildVisuals();
        }

        /// <summary>Flat distance check used by the HUD and the vehicle input.</summary>
        public bool IsInRange(Vector3 worldPosition)
        {
            return FlatDistanceSquared(worldPosition) <= ServiceRadius * ServiceRadius;
        }

        private float FlatDistanceSquared(Vector3 worldPosition)
        {
            Vector3 delta = worldPosition - transform.position;
            delta.y = 0f;
            return delta.sqrMagnitude;
        }

        /// <summary>
        /// The solid canopy would hide the follow camera target once the player
        /// or a machine drives underneath it, so the roof is cut away while
        /// someone is on the pad. The open frame and sign stay visible.
        /// </summary>
        private void UpdateCanopyCutaway()
        {
            bool hide = FlatDistanceSquared(_player.transform.position)
                        <= CanopyCutawayRadius * CanopyCutawayRadius;

            if (!hide && _context != null && _context.Vehicles != null)
            {
                VehicleController active = _context.Vehicles.ActiveVehicle;
                hide = active != null
                       && FlatDistanceSquared(active.transform.position)
                       <= CanopyCutawayRadius * CanopyCutawayRadius;
            }

            if (_canopyRoof != null && _canopyRoof.activeSelf == hide)
            {
                _canopyRoof.SetActive(!hide);
            }

            if (_canopyTrim != null && _canopyTrim.activeSelf == hide)
            {
                _canopyTrim.SetActive(!hide);
            }
        }

        private void Update()
        {
            if (_player == null)
            {
                return;
            }

            Vector3 delta = _player.transform.position - transform.position;
            delta.y = 0f;
            PlayerInRange = delta.sqrMagnitude <= ServiceRadius * ServiceRadius;
            UpdateCanopyCutaway();

            if (_context == null || _context.Vehicles == null)
            {
                return;
            }

            // Walking up to the station and pressing X opens the detailed
            // refuel/repair panel. VehicleManager skips its quick field
            // service while the player stands inside the same zone, so the
            // two systems never consume the key twice.
            if (PlayerInRange
                && !_context.Vehicles.IsDriving
                && !UIManager.IsModalOpen
                && Input.GetKeyDown(KeyCode.X)
                && _context.UI != null
                && _context.UI.Panels != null)
            {
                _context.UI.Panels.OpenService();
            }
        }

        private void RefreshNearby()
        {
            _nearby.Clear();
            if (_context == null || _context.Vehicles == null)
            {
                return;
            }

            IReadOnlyList<VehicleController> tractors = _context.Vehicles.Tractors;
            for (int i = 0; i < tractors.Count; i++)
            {
                Consider(tractors[i]);
            }

            IReadOnlyList<VehicleController> combines = _context.Vehicles.Combines;
            for (int i = 0; i < combines.Count; i++)
            {
                Consider(combines[i]);
            }
        }

        private void Consider(VehicleController vehicle)
        {
            if (vehicle != null && IsInRange(vehicle.transform.position))
            {
                _nearby.Add(vehicle);
            }
        }

        public string GetPrompt()
        {
            RefreshNearby();

            if (_nearby.Count == 0)
            {
                return "X — СТО: станция обслуживания\nЗагоните трактор или комбайн на площадку";
            }

            if (_nearby.Count == 1)
            {
                return "X — СТО: станция обслуживания\nНа площадке: " + _nearby[0].DisplayName;
            }

            return "X — СТО: станция обслуживания\nНа площадке техники: " + _nearby.Count;
        }

        public string GetDrivingPrompt(VehicleController vehicle)
        {
            if (vehicle == null || _context == null || _context.Vehicles == null)
            {
                return string.Empty;
            }

            if (!vehicle.NeedsService)
            {
                return "СТО · " + vehicle.DisplayName + " в порядке\nX — быстрое обслуживание";
            }

            int cost = _context.Vehicles.GetServiceCost(vehicle);
            return "X — СТО: заправить и отремонтировать\n"
                   + vehicle.DisplayName
                   + " · "
                   + Format.Money(cost);
        }

        private void BuildVisuals()
        {
            var root = transform;

            GameObject pad = CreateCube(
                root,
                "Service Pad",
                new Vector3(0f, 0.025f, 0f),
                new Vector3(12f, 0.05f, 9f),
                Quaternion.identity,
                Palette.Concrete,
                false);
            pad.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            // Yellow edge strip makes the drive-in zone obvious from the yard.
            CreateCube(root, "Pad Edge Front", new Vector3(0f, 0.06f, -4.45f), new Vector3(12f, 0.04f, 0.14f), Quaternion.identity, Palette.PlayerAccent, false);
            CreateCube(root, "Pad Edge Back", new Vector3(0f, 0.06f, 4.45f), new Vector3(12f, 0.04f, 0.14f), Quaternion.identity, Palette.PlayerAccent, false);
            CreateCube(root, "Pad Edge Left", new Vector3(-5.93f, 0.06f, 0f), new Vector3(0.14f, 0.04f, 9f), Quaternion.identity, Palette.PlayerAccent, false);
            CreateCube(root, "Pad Edge Right", new Vector3(5.93f, 0.06f, 0f), new Vector3(0.14f, 0.04f, 9f), Quaternion.identity, Palette.PlayerAccent, false);

            // Open canopy: four posts, a flat roof and a low back wall.
            CreateCube(root, "Post Front L", new Vector3(-5.2f, 2.2f, -3.7f), new Vector3(0.3f, 4.4f, 0.3f), Quaternion.identity, Palette.Dark, true);
            CreateCube(root, "Post Front R", new Vector3(5.2f, 2.2f, -3.7f), new Vector3(0.3f, 4.4f, 0.3f), Quaternion.identity, Palette.Dark, true);
            CreateCube(root, "Post Back L", new Vector3(-5.2f, 2.2f, 3.7f), new Vector3(0.3f, 4.4f, 0.3f), Quaternion.identity, Palette.Dark, true);
            CreateCube(root, "Post Back R", new Vector3(5.2f, 2.2f, 3.7f), new Vector3(0.3f, 4.4f, 0.3f), Quaternion.identity, Palette.Dark, true);
            _canopyRoof = CreateCube(root, "Canopy Roof", new Vector3(0f, 4.55f, 0f), new Vector3(11.7f, 0.3f, 8.8f), Quaternion.identity, Palette.SiloRoof, false);
            _canopyTrim = CreateCube(root, "Canopy Trim", new Vector3(0f, 4.32f, -4.3f), new Vector3(11.2f, 0.16f, 0.18f), Quaternion.identity, Palette.PlayerAccent, false);
            CreateCube(root, "Back Wall", new Vector3(0f, 1.15f, 4.15f), new Vector3(11.2f, 2.3f, 0.28f), Quaternion.identity, Palette.Wood, true);

            // Fuel pump and hose.
            CreateCube(root, "Fuel Pump", new Vector3(-4.3f, 0.95f, -2.25f), new Vector3(0.95f, 1.9f, 0.6f), Quaternion.identity, Palette.PlayerAccent, true);
            CreateCube(root, "Pump Display", new Vector3(-4.3f, 1.35f, -2.56f), new Vector3(0.52f, 0.34f, 0.06f), Quaternion.identity, Palette.Dark, false);
            CreateCube(root, "Pump Base", new Vector3(-4.3f, 0.09f, -2.25f), new Vector3(1.2f, 0.18f, 0.85f), Quaternion.identity, Palette.Dark, false);
            CreateCube(root, "Pump Hose", new Vector3(-3.78f, 0.8f, -2.25f), new Vector3(0.08f, 1.3f, 0.08f), Quaternion.identity, Palette.Dark, false);

            // Small compressor / air point.
            CreateCube(root, "Air Point", new Vector3(-2.85f, 0.55f, -2.25f), new Vector3(0.7f, 1.1f, 0.55f), Quaternion.identity, Palette.Silo, true);
            CreateCube(root, "Air Point Top", new Vector3(-2.85f, 1.16f, -2.25f), new Vector3(0.55f, 0.12f, 0.45f), Quaternion.identity, Palette.Dark, false);

            // Tool cabinet and a couple of barrels under the canopy.
            CreateCube(root, "Tool Cabinet", new Vector3(4.35f, 0.8f, 1.4f), new Vector3(1.7f, 1.6f, 0.75f), Quaternion.identity, Palette.Wood, true);
            CreateCube(root, "Tool Cabinet Top", new Vector3(4.35f, 1.63f, 1.4f), new Vector3(1.8f, 0.1f, 0.85f), Quaternion.identity, Palette.Dark, false);
            CreateCylinder(root, "Oil Barrel A", new Vector3(2.7f, 0.45f, 3.1f), new Vector3(0.55f, 0.45f, 0.55f), Palette.Rock, false);
            CreateCylinder(root, "Oil Barrel B", new Vector3(3.35f, 0.45f, 3.15f), new Vector3(0.55f, 0.45f, 0.55f), Palette.SiloRoof, false);

            // Diesel tank beside the canopy, with its own label.
            CreateCylinder(root, "Diesel Tank", new Vector3(7.6f, 1.25f, 2.6f), new Vector3(2.3f, 1.25f, 2.3f), Palette.Silo, true);
            CreateCylinder(root, "Diesel Tank Cap", new Vector3(7.6f, 2.53f, 2.6f), new Vector3(2.35f, 0.08f, 2.35f), Palette.SiloRoof, false);
            CreateCube(root, "Tank Pipe", new Vector3(6.5f, 0.55f, 2.6f), new Vector3(0.7f, 0.16f, 0.16f), Quaternion.identity, Palette.Dark, false);

            WorldLabel.Create(
                root,
                "СТО",
                new Vector3(0f, 6.05f, 0f),
                SignColor,
                5.5f);
            WorldLabel.Create(
                root,
                "ЗАПРАВКА · РЕМОНТ",
                new Vector3(0f, 5.35f, 0f),
                new Color(0.98f, 0.92f, 0.72f),
                2.6f);
            WorldLabel.Create(
                root,
                "ДИЗЕЛЬ",
                new Vector3(-4.3f, 2.55f, -2.25f),
                new Color(0.98f, 0.92f, 0.72f),
                1.7f);
            WorldLabel.Create(
                root,
                "ТОПЛИВО",
                new Vector3(7.6f, 3.25f, 2.6f),
                new Color(0.98f, 0.92f, 0.72f),
                1.9f);
        }

        private static GameObject CreateCube(
            Transform parent,
            string name,
            Vector3 position,
            Vector3 scale,
            Quaternion rotation,
            Material material,
            bool collider)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = position;
            cube.transform.localRotation = rotation;
            cube.transform.localScale = scale;
            cube.GetComponent<Renderer>().sharedMaterial = material;

            if (collider)
            {
                Collider box = cube.GetComponent<Collider>();
                if (box != null)
                {
                    box.sharedMaterial = PhysicsMaterials.Ground;
                }
            }
            else
            {
                RuntimeUtility.Destroy(cube.GetComponent<Collider>());
            }

            return cube;
        }

        private static GameObject CreateCylinder(
            Transform parent,
            string name,
            Vector3 position,
            Vector3 scale,
            Material material,
            bool collider)
        {
            var cylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cylinder.name = name;
            cylinder.transform.SetParent(parent, false);
            cylinder.transform.localPosition = position;
            cylinder.transform.localScale = scale;
            cylinder.GetComponent<Renderer>().sharedMaterial = material;

            if (collider)
            {
                Collider capsule = cylinder.GetComponent<Collider>();
                if (capsule != null)
                {
                    capsule.sharedMaterial = PhysicsMaterials.Ground;
                }
            }
            else
            {
                RuntimeUtility.Destroy(cylinder.GetComponent<Collider>());
            }

            return cylinder;
        }
    }
}
