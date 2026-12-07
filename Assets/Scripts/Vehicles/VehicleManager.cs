using System;
using System.Collections.Generic;
using System.Text;
using Farm3D.Core;
using Farm3D.Economy;
using Farm3D.Fields;
using Farm3D.Player;
using Farm3D.UI;
using UnityEngine;

namespace Farm3D.Vehicles
{
    /// <summary>
    /// Owns the machinery fleet: one starter tractor, combine, trailer and three
    /// implements, plus any machines bought in the Stage 5 shop. Handles
    /// entering/exiting vehicles, driving input, hitching, unloading, fuel,
    /// wear, servicing and save/load state.
    /// </summary>
    public sealed class VehicleManager : MonoBehaviour
    {
        private const float DieselPricePerLiter = 35f;
        private const int RepairCostPerPercent = 20;
        private const float EnterRadius = 6f;

        // Hitching needs a real reverse approach: the trailer hull is ~4.9 m
        // long, so 5 m between the origins already means bumper to bumper.
        private const float HitchRadius = 5f;
        private const float TrailerUnloadRadius = 18f;

        private GameContext _context;
        private GameConfig _config;
        private CropDatabase _crops;
        private Wallet _wallet;
        private HUD _hud;
        private PlayerController _player;
        private CameraRig _cameraRig;
        private FieldManager _fields;
        private FieldInteraction _interaction;
        private SellPoint _sellPoint;
        private Transform _vehiclesRoot;
        private MachineCatalog _catalog;
        private VehicleController _tractor;
        private VehicleController _combine;
        private TrailerController _trailer;
        private readonly List<VehicleController> _tractors = new List<VehicleController>(2);
        private readonly List<VehicleController> _combines = new List<VehicleController>(2);
        private readonly List<TrailerController> _trailers = new List<TrailerController>(2);
        private readonly Dictionary<VehicleController, CombineHarvester> _harvesters =
            new Dictionary<VehicleController, CombineHarvester>();
        private readonly List<ImplementController> _implements = new List<ImplementController>(4);
        private readonly List<string> _implementIds = new List<string>(4);
        private int _implementIndex;
        private VehicleController _active;
        private int _cropIndex;
        private float _lastPushToastAt = -10f;

        public VehicleController Tractor => _tractor;
        public VehicleController Combine => _combine;
        public TrailerController Trailer => _trailer;
        public IReadOnlyList<VehicleController> Tractors => _tractors;
        public IReadOnlyList<VehicleController> Combines => _combines;
        public IReadOnlyList<TrailerController> Trailers => _trailers;
        public IReadOnlyList<ImplementController> Implements => _implements;
        public VehicleController ActiveVehicle => _active;
        public bool IsDriving => _active != null;
        public int SelectedImplementIndex => _implementIndex;
        public int SelectedCropIndex => _cropIndex;
        public Vector3 LastExitVehiclePosition { get; private set; }
        public Vector3 LastExitPlayerPosition { get; private set; }
        public bool LastExitWasFallback { get; private set; }

        public ImplementController ActiveImplement =>
            FindAttachedImplement(_active != null ? _active : _tractor);

        public TrailerController ActiveTrailer =>
            FindAttachedTrailer(_active != null ? _active : _tractor);

        public CropDefinition SelectedCrop
        {
            get
            {
                if (_crops == null || _crops.Count == 0)
                {
                    return null;
                }

                _cropIndex = Mathf.Clamp(_cropIndex, 0, _crops.Count - 1);
                return _crops.Crops[_cropIndex];
            }
        }

        public static VehicleManager Create(GameContext context)
        {
            var go = new GameObject("Vehicles");
            go.transform.SetParent(context.Root, false);

            var manager = go.AddComponent<VehicleManager>();
            manager.Build(context);
            return manager;
        }

        private void Build(GameContext context)
        {
            _context = context;
            _config = context.Config;
            _crops = context.Crops;
            _wallet = context.Wallet;
            _hud = context.UI != null ? context.UI.Hud : null;
            _player = context.Player;
            _cameraRig = context.Camera;
            _fields = context.Fields;
            _interaction = context.Interaction;
            _sellPoint = context.SellPoint;
            _vehiclesRoot = transform;
            _catalog = MachineCatalog.Load();

            _tractor = CreateTractor(
                GetDefinition("tractor"),
                new Vector3(2f, 0f, -70f),
                0f);

            CreateStarterImplements();

            _combine = CreateCombine(
                GetDefinition("combine"),
                new Vector3(-8f, 0f, -70f),
                0f);

            _trailer = CreateTrailer(
                GetDefinition("trailer"),
                TrailerParkingPosition(0),
                0f);

            RefreshPrimaryRefs();
            _implementIndex = -1;
        }

        private MachineDefinition GetDefinition(string id)
        {
            MachineDefinition definition = _catalog != null ? _catalog.Get(id) : null;
            if (definition == null)
            {
                Debug.LogError("Farm3D: machine definition is missing: " + id);
            }

            return definition;
        }

        private VehicleController CreateTractor(MachineDefinition definition, Vector3 position, float yaw)
        {
            if (definition == null)
            {
                return null;
            }

            string name = _tractors.Count == 0 ? "Tractor" : "Tractor " + (_tractors.Count + 1);
            VehicleController vehicle = CreateVehicle(definition, name, position, yaw);
            if (vehicle != null)
            {
                _tractors.Add(vehicle);
            }

            return vehicle;
        }

        private VehicleController CreateCombine(MachineDefinition definition, Vector3 position, float yaw)
        {
            if (definition == null)
            {
                return null;
            }

            string name = _combines.Count == 0 ? "Combine" : "Combine " + (_combines.Count + 1);
            VehicleController vehicle = CreateVehicle(definition, name, position, yaw);
            if (vehicle == null)
            {
                return null;
            }

            _combines.Add(vehicle);
            CreateHarvester(vehicle, definition.CapacityL);
            return vehicle;
        }

        private TrailerController CreateTrailer(MachineDefinition definition, Vector3 position, float yaw)
        {
            if (definition == null)
            {
                return null;
            }

            string name = _trailers.Count == 0 ? "Trailer" : "Trailer " + (_trailers.Count + 1);
            GameObject root = CreateModelRoot(name, definition.ModelPath, position, yaw, out GameObject visual);
            var trailer = root.AddComponent<TrailerController>();
            trailer.Initialize(_vehiclesRoot, definition.CapacityL > 0f ? definition.CapacityL : 12000f);
            MassBody.Attach(root, definition.EffectiveMassKg, false, false);
            root.layer = VehicleController.AttachmentLayer;
            var shove = root.AddComponent<MachineShove>();
            shove.Configure();
            VehicleWheelVisual.AttachToTrailer(trailer, visual, definition.Id);
            trailer.Grain = TrailerGrainVisual.Attach(trailer, visual);
            _trailers.Add(trailer);

            // Parked trailers keep the hitch turned to the left side: the
            // earlier +90 degree turn pointed it the wrong way, so the parked
            // yaw is now -90 degrees (the requested 180 degree flip).
            trailer.RotateYaw(-90f);

            if (_sellPoint != null)
            {
                _sellPoint.RegisterExternalCargo(trailer.Cargo, trailer.transform);
            }

            return trailer;
        }

        private VehicleController CreateVehicle(
            MachineDefinition definition,
            string name,
            Vector3 position,
            float yaw)
        {
            GameObject root = CreateModelRoot(name, definition.ModelPath, position, yaw, out GameObject visual);
            var vehicle = root.AddComponent<VehicleController>();
            vehicle.Initialize(
                definition.DisplayName,
                definition.MaxForward,
                definition.MaxReverse,
                definition.Acceleration,
                definition.TurnRate,
                definition.FuelCapacityL,
                definition.FuelL);

            MassBody.Attach(root, definition.EffectiveMassKg, false, false);
            var shove = root.AddComponent<MachineShove>();
            shove.Configure();
            VehicleWheelVisual.AttachToVehicle(vehicle, visual, definition.Id);
            vehicle.OnBlocked += message => _hud?.ShowToast(message);
            vehicle.OnFuelEmpty += () =>
                _hud?.ShowToast("Топливо закончилось. Обслужите " + vehicle.DisplayName + " (H).");
            vehicle.OnPushed += mass =>
            {
                if (Time.unscaledTime - _lastPushToastAt < 2f)
                {
                    return;
                }

                _lastPushToastAt = Time.unscaledTime;
                _hud?.ShowToast("Толкнул предмет: " + Format.Number(Mathf.RoundToInt(mass)) + " кг.");
            };
            vehicle.OnShoved += mass =>
            {
                if (Time.unscaledTime - _lastPushToastAt < 2f)
                {
                    return;
                }

                _lastPushToastAt = Time.unscaledTime;
                _hud?.ShowToast("Сдвинул технику: " + Format.Number(Mathf.RoundToInt(mass)) + " кг.");
            };
            return vehicle;
        }

        private GameObject CreateModelRoot(
            string name,
            string modelPath,
            Vector3 position,
            float yaw,
            out GameObject visual)
        {
            var root = new GameObject(name);
            root.transform.SetParent(_vehiclesRoot, false);
            root.transform.position = new Vector3(position.x, 0.05f, position.z);
            root.transform.rotation = Quaternion.identity;
            root.layer = VehicleController.VehicleLayer;

            GameObject prefab = ModelLibrary.Load(modelPath);
            visual = prefab != null ? Instantiate(prefab, root.transform, false) : null;

            if (visual != null)
            {
                visual.name = name + " Visual";
                visual.transform.localPosition = Vector3.zero;

                Bounds bounds = ModelLibrary.CalculateBounds(visual);
                var box = root.AddComponent<BoxCollider>();
                box.center = root.transform.InverseTransformPoint(bounds.center);
                box.size = new Vector3(
                    Mathf.Max(0.6f, bounds.size.x * 0.8f),
                    Mathf.Max(0.6f, bounds.size.y * 0.78f),
                    Mathf.Max(0.6f, bounds.size.z * 0.9f));
                box.sharedMaterial = PhysicsMaterials.Vehicle;
            }

            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            return root;
        }

        private void CreateStarterImplements()
        {
            if (_catalog == null || _catalog.Machines == null)
            {
                return;
            }

            for (int i = 0; i < _catalog.Machines.Length; i++)
            {
                MachineDefinition definition = _catalog.Machines[i];
                if (definition != null && definition.IsImplement && definition.OwnedAtStart)
                {
                    CreateImplement(definition.Id, definition);
                }
            }
        }

        private ImplementController CreateImplement(string id, MachineDefinition definition)
        {
            if (definition == null)
            {
                return null;
            }

            int index = _implements.Count;
            return CreateImplementAt(id, definition, ImplementParkingPosition(index), 0f);
        }

        private ImplementController CreateImplementAt(
            string id,
            MachineDefinition definition,
            Vector3 position,
            float yaw)
        {
            if (definition == null)
            {
                return null;
            }

            GameObject root = CreateModelRoot(
                "Implement " + definition.DisplayName,
                definition.ModelPath,
                position,
                yaw,
                out _);
            var implement = root.AddComponent<ImplementController>();
            implement.Initialize(
                _vehiclesRoot,
                definition.DisplayName,
                definition.ImplementOperation,
                definition.WorkingWidth,
                definition.WorkOffset,
                _config,
                _crops,
                _wallet,
                _hud,
                _fields,
                () => SelectedCrop);

            MassBody.Attach(root, definition.EffectiveMassKg, false, false);
            _implements.Add(implement);
            _implementIds.Add(id);
            root.layer = VehicleController.AttachmentLayer;
            var shove = root.AddComponent<MachineShove>();
            shove.Configure();
            return implement;
        }

        private static Vector3 ImplementParkingPosition(int index)
        {
            int column = Mathf.Max(0, index) % 3;
            int row = Mathf.Max(0, index) / 3;
            // Parked implements are kept well away from the fence so they do
            // not stand jammed against it and stay reachable for the hitch.
            return new Vector3(-13f - column * 5f, 0f, -90f - row * 5f);
        }

        private static Vector3 TrailerParkingPosition(int index)
        {
            // Parked trailers stay on the original yard spot: the old z=-85
            // put them straight inside the shop building at (10, -88), while
            // z=-60 left them brushing the north fence line at z=-58.
            return new Vector3(9f + Mathf.Max(0, index) * 7f, 0f, -64f);
        }

        private void CreateHarvester(VehicleController combine, float tankCapacityL)
        {
            if (combine == null)
            {
                return;
            }

            var headerRoot = new GameObject("Combine Header");
            headerRoot.transform.SetParent(combine.transform, false);
            headerRoot.transform.localPosition = new Vector3(0f, 0f, 0.1f);

            GameObject prefab = ModelLibrary.Load("Models/Vehicles/CombineHeader");
            if (prefab != null)
            {
                GameObject visual = Instantiate(prefab, headerRoot.transform, false);
                visual.name = "Combine Header Visual";
                visual.transform.localPosition = Vector3.zero;
            }

            // The header is 6 m wide and hangs in front of the chassis, so it
            // needs its own real collider. VehicleController sweeps this box
            // before each drive step, which stops the combine before the
            // header clips through fences, trees or a crate.
            var headerCollider = headerRoot.AddComponent<BoxCollider>();
            Bounds headerBounds = ModelLibrary.CalculateBounds(headerRoot);
            if (headerBounds.size.sqrMagnitude > 0.01f)
            {
                headerCollider.center = headerRoot.transform.InverseTransformPoint(headerBounds.center);
                headerCollider.size = new Vector3(
                    Mathf.Max(0.6f, headerBounds.size.x * 0.92f),
                    Mathf.Max(0.6f, headerBounds.size.y * 0.9f),
                    Mathf.Max(0.6f, headerBounds.size.z * 0.94f));
            }
            else
            {
                headerCollider.center = new Vector3(0f, 0.65f, 1f);
                headerCollider.size = new Vector3(6f, 1.2f, 2f);
            }

            headerCollider.sharedMaterial = PhysicsMaterials.Vehicle;
            headerRoot.layer = VehicleController.AttachmentLayer;
            combine.RegisterSweepProbe(headerCollider);

            var harvester = combine.gameObject.AddComponent<CombineHarvester>();
            harvester.Initialize(
                combine,
                headerRoot.transform,
                _fields,
                _hud,
                tankCapacityL > 0f ? tankCapacityL : 5000f);
            combine.Worker = harvester;
            _harvesters[combine] = harvester;
        }

        private CombineHarvester GetHarvester(VehicleController combine)
        {
            return combine != null && _harvesters.TryGetValue(combine, out CombineHarvester harvester)
                ? harvester
                : null;
        }

        private void Update()
        {
            if (_player == null || UIManager.IsModalOpen)
            {
                return;
            }

            if (Input.GetKeyDown(KeyCode.F))
            {
                if (_active != null)
                {
                    ExitVehicle();
                }
                else
                {
                    TryEnterNearest();
                }

                return;
            }

            if (_active == null)
            {
                // H now toggles the HUD overlay (see HUD), so servicing moved to X.
                if (Input.GetKeyDown(KeyCode.X))
                {
                    TryServiceNearest();
                }

                return;
            }

            HandleDrivingInput();
        }

        private void HandleDrivingInput()
        {
            if (Input.GetKeyDown(KeyCode.Space))
            {
                ToggleWork();
            }

            if (Input.GetKeyDown(KeyCode.G))
            {
                ToggleAttachment();
            }

            if (Input.GetKeyDown(KeyCode.U))
            {
                UnloadCombine();
            }

            if (Input.GetKeyDown(KeyCode.P))
            {
                SellTrailerCargo();
            }

            if (Input.GetKeyDown(KeyCode.V))
            {
                CycleCrop();
            }

            float throttle = 0f;
            if (Input.GetKey(KeyCode.W))
            {
                throttle += 1f;
            }

            if (Input.GetKey(KeyCode.S))
            {
                throttle -= 1f;
            }

            float steer = 0f;
            if (Input.GetKey(KeyCode.A))
            {
                steer -= 1f;
            }

            if (Input.GetKey(KeyCode.D))
            {
                steer += 1f;
            }

            if (Input.GetKeyDown(KeyCode.T))
            {
                _context?.Clock?.AdvanceHours(1);
                _hud?.ShowToast("Время: +1 час");
            }

            if (Input.GetKeyDown(KeyCode.Y))
            {
                _context?.Clock?.AdvanceHours(24);
                _hud?.ShowToast("Время: +1 день");
            }

            _active.Tick(Time.deltaTime, throttle, steer);
        }

        public void Enter(VehicleController vehicle)
        {
            EnterInternal(vehicle, true);
        }

        private void EnterInternal(VehicleController vehicle, bool notify)
        {
            if (vehicle == null || _active == vehicle)
            {
                return;
            }

            if (_active != null)
            {
                ExitVehicleInternal(false);
            }

            _active = vehicle;
            _active.SetDriverActive(true);
            if (_tractors.Contains(_active))
            {
                _active.Worker = FindAttachedImplement(_active);
            }

            _player.gameObject.SetActive(false);
            _cameraRig?.SetTarget(_active.transform);
            if (_interaction != null)
            {
                _interaction.enabled = false;
            }

            if (notify)
            {
                _hud?.ShowToast("Вы сели в " + _active.DisplayName + ". W/S — газ, A/D — руль, F — выйти.");
            }
        }

        public void ExitVehicle()
        {
            ExitVehicleInternal(true);
        }

        private void ExitVehicleInternal(bool notify)
        {
            if (_active == null)
            {
                return;
            }

            VehicleController vehicle = _active;
            vehicle.Worker?.SetLowered(false);
            vehicle.SetDriverActive(false);

            Vector3 vehiclePosition = vehicle.transform.position;
            Vector3 right = vehicle.transform.right;
            right.y = 0f;
            right = right.sqrMagnitude > 0.0001f ? right.normalized : Vector3.right;
            Vector3 forward = vehicle.transform.forward;
            forward.y = 0f;
            forward = forward.sqrMagnitude > 0.0001f ? forward.normalized : Vector3.forward;

            Vector3[] offsets =
            {
                right * 3.4f,
                -right * 3.4f,
                -forward * 5.4f + right * 1.8f,
                -forward * 5.4f - right * 1.8f,
                forward * 5.4f,
                right * 5.2f,
                -right * 5.2f
            };

            Vector3 chosen = vehiclePosition - forward * 5.4f + right * 1.8f;
            bool fallback = true;
            for (int i = 0; i < offsets.Length; i++)
            {
                Vector3 candidate = vehiclePosition + offsets[i];
                candidate.y = 0.2f;
                SampleGround(ref candidate);

                if (!IsSpawnBlocked(candidate, vehicle))
                {
                    chosen = candidate;
                    fallback = false;
                    break;
                }
            }

            chosen = WorldBounds.Clamp(chosen);
            LastExitVehiclePosition = vehiclePosition;
            LastExitPlayerPosition = chosen;
            LastExitWasFallback = fallback;

            _active = null;

            CharacterController controller = _player != null
                ? _player.GetComponent<CharacterController>()
                : null;
            if (controller != null)
            {
                controller.enabled = false;
            }

            if (_player != null)
            {
                _player.gameObject.SetActive(true);
                _player.transform.position = chosen;
                _player.transform.rotation = Quaternion.Euler(0f, vehicle.transform.eulerAngles.y, 0f);
                _player.ResetMotion();
            }

            if (controller != null)
            {
                controller.enabled = true;
            }

            _cameraRig?.SetTarget(_player != null ? _player.transform : vehicle.transform);
            if (_interaction != null)
            {
                _interaction.enabled = true;
            }

            if (notify)
            {
                _hud?.ShowToast("Вы вышли из техники.");
            }
        }

        private static void SampleGround(ref Vector3 position)
        {
            if (Physics.Raycast(
                    position + Vector3.up * 5f,
                    Vector3.down,
                    out RaycastHit hit,
                    10f,
                    ~(1 << VehicleController.VehicleLayer),
                    QueryTriggerInteraction.Ignore))
            {
                position.y = Mathf.Max(0.15f, hit.point.y + 0.12f);
            }
        }

        private bool IsSpawnBlocked(Vector3 position, VehicleController vehicle)
        {
            Collider[] hits = Physics.OverlapCapsule(
                position + Vector3.up * 0.5f,
                position + Vector3.up * 1.6f,
                0.38f,
                ~0,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < hits.Length; i++)
            {
                Collider hit = hits[i];
                if (hit == null)
                {
                    continue;
                }

                if (vehicle != null
                    && (hit.transform == vehicle.transform || hit.transform.IsChildOf(vehicle.transform)))
                {
                    continue;
                }

                if (_player != null
                    && (hit.transform == _player.transform || hit.transform.IsChildOf(_player.transform)))
                {
                    continue;
                }

                return true;
            }

            return false;
        }

        private void TryEnterNearest()
        {
            VehicleController nearest = FindNearestVehicle(EnterRadius);
            if (nearest != null)
            {
                Enter(nearest);
            }
        }

        private void TryServiceNearest()
        {
            VehicleController nearest = FindNearestVehicle(EnterRadius);
            if (nearest != null)
            {
                Service(nearest);
            }
        }

        private VehicleController FindNearestVehicle(float radius)
        {
            if (_player == null)
            {
                return null;
            }

            Vector3 origin = _player.transform.position;
            VehicleController best = null;
            float bestDistance = radius * radius;

            for (int i = 0; i < _tractors.Count; i++)
            {
                Consider(_tractors[i]);
            }

            for (int i = 0; i < _combines.Count; i++)
            {
                Consider(_combines[i]);
            }

            return best;

            void Consider(VehicleController vehicle)
            {
                if (vehicle == null)
                {
                    return;
                }

                Vector3 delta = vehicle.transform.position - origin;
                delta.y = 0f;
                float distance = delta.sqrMagnitude;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = vehicle;
                }
            }
        }

        private TrailerController FindNearestTrailer(
            Vector3 origin,
            float radius,
            VehicleController hitchTo = null)
        {
            TrailerController best = null;
            float bestDistance = radius * radius;

            for (int i = 0; i < _trailers.Count; i++)
            {
                TrailerController trailer = _trailers[i];
                if (trailer == null)
                {
                    continue;
                }

                // Hitching only considers free trailers; unloading may use any.
                if (hitchTo != null && trailer.IsAttached)
                {
                    continue;
                }

                Vector3 delta = trailer.transform.position - origin;
                delta.y = 0f;
                float distance = delta.sqrMagnitude;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = trailer;
                }
            }

            return best;
        }

        private TrailerController FindAttachedTrailer(VehicleController tractor)
        {
            for (int i = 0; i < _trailers.Count; i++)
            {
                TrailerController trailer = _trailers[i];
                if (trailer != null && trailer.IsAttached && trailer.Tractor == tractor)
                {
                    return trailer;
                }
            }

            return null;
        }

        private ImplementController FindAttachedImplement(VehicleController tractor)
        {
            if (tractor == null)
            {
                return null;
            }

            for (int i = 0; i < _implements.Count; i++)
            {
                ImplementController implement = _implements[i];
                if (implement != null && implement.IsAttached && implement.Tractor == tractor)
                {
                    return implement;
                }
            }

            return null;
        }

        private ImplementController FindNearestFreeImplement(Vector3 origin, float radius)
        {
            ImplementController best = null;
            float bestDistance = radius * radius;

            for (int i = 0; i < _implements.Count; i++)
            {
                ImplementController implement = _implements[i];
                if (implement == null || implement.IsAttached)
                {
                    continue;
                }

                Vector3 delta = implement.transform.position - origin;
                delta.y = 0f;
                float distance = delta.sqrMagnitude;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = implement;
                }
            }

            return best;
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            Vector3 delta = a - b;
            delta.y = 0f;
            return delta.magnitude;
        }

        /// <summary>
        /// Distance to the closest free machine that could be hitched, or -1
        /// when nothing free is left. Used by the prompts so the player sees
        /// how much closer the reverse approach still has to be.
        /// </summary>
        private float NearestHitchDistance(VehicleController tractor)
        {
            if (tractor == null)
            {
                return -1f;
            }

            Vector3 origin = tractor.transform.position;
            float best = -1f;

            for (int i = 0; i < _trailers.Count; i++)
            {
                TrailerController trailer = _trailers[i];
                if (trailer == null || trailer.IsAttached)
                {
                    continue;
                }

                float distance = trailer.DistanceTo(origin);
                if (best < 0f || distance < best)
                {
                    best = distance;
                }
            }

            for (int i = 0; i < _implements.Count; i++)
            {
                ImplementController implement = _implements[i];
                if (implement == null || implement.IsAttached)
                {
                    continue;
                }

                float distance = FlatDistance(implement.transform.position, origin);
                if (best < 0f || distance < best)
                {
                    best = distance;
                }
            }

            return best;
        }

        public bool Service(VehicleController vehicle)
        {
            if (vehicle == null)
            {
                return false;
            }

            if (!vehicle.NeedsService)
            {
                _hud?.ShowToast("Техника в порядке.");
                return false;
            }

            int cost = vehicle.GetServiceCost(DieselPricePerLiter, RepairCostPerPercent);
            if (_wallet != null && !_wallet.CanAfford(cost))
            {
                _hud?.ShowToast("Недостаточно денег на обслуживание: " + Format.Money(cost));
                return false;
            }

            _wallet?.Spend(cost);
            vehicle.Refuel();
            vehicle.Repair();
            _hud?.ShowToast("Обслуживание " + vehicle.DisplayName + ": -" + Format.Money(cost));
            return true;
        }

        public void ToggleWork()
        {
            if (_active == null || _active.Worker == null)
            {
                return;
            }

            _active.Worker.SetLowered(!_active.Worker.Lowered);
        }

        public void SetWorkLowered(bool lowered)
        {
            if (_active == null || _active.Worker == null)
            {
                return;
            }

            _active.Worker.SetLowered(lowered);
        }

        public void SelectImplement(int index)
        {
            SelectImplementInternal(index, false);
        }

        private void SelectImplementInternal(int index, bool notify)
        {
            if (_tractor == null)
            {
                return;
            }

            if (index < 0 || index >= _implements.Count)
            {
                DetachRearAttachment(_tractor, notify);
                _implementIndex = -1;
                return;
            }

            AttachImplementTo(_implements[index], _tractor, notify);
        }

        public void CycleCrop()
        {
            if (_crops == null || _crops.Count == 0)
            {
                return;
            }

            _cropIndex = (_cropIndex + 1) % _crops.Count;
            _hud?.ShowToast("Культура: " + SelectedCrop.DisplayName);
        }

        /// <summary>
        /// G while driving: hitch or release the nearest rear attachment.
        /// There is exactly one rear slot, shared by trailers and implements.
        /// </summary>
        public void ToggleAttachment()
        {
            if (_active == null || !_tractors.Contains(_active))
            {
                _hud?.ShowToast("Сцепка доступна с трактора.");
                return;
            }

            ToggleRearAttachment(_active);
        }

        public bool ToggleRearAttachment(VehicleController tractor)
        {
            if (tractor == null || !_tractors.Contains(tractor))
            {
                return false;
            }

            if (FindAttachedTrailer(tractor) != null || FindAttachedImplement(tractor) != null)
            {
                DetachRearAttachment(tractor, true);
                return true;
            }

            Vector3 origin = tractor.transform.position;
            TrailerController trailer = FindNearestTrailer(origin, HitchRadius, tractor);
            ImplementController implement = FindNearestFreeImplement(origin, HitchRadius);

            float trailerDistance = trailer != null ? trailer.DistanceTo(origin) : float.MaxValue;
            float implementDistance = implement != null
                ? FlatDistance(implement.transform.position, origin)
                : float.MaxValue;

            if (trailer == null && implement == null)
            {
                float nearest = NearestHitchDistance(tractor);
                _hud?.ShowToast(nearest < 0f
                    ? "Свободных прицепов и орудий нет."
                    : "До сцепки "
                      + Mathf.RoundToInt(nearest)
                      + " м — подъедьте задом вплотную.");
                return false;
            }

            if (implement != null && implementDistance <= trailerDistance)
            {
                AttachImplementTo(implement, tractor, true);
            }
            else
            {
                AttachTrailerTo(trailer, tractor, true);
            }

            return true;
        }

        private void AttachImplementTo(
            ImplementController implement,
            VehicleController tractor,
            bool notify)
        {
            if (implement == null || tractor == null)
            {
                return;
            }

            DetachRearAttachment(tractor, false);
            implement.AttachTo(tractor);
            tractor.Worker = implement;
            if (tractor == _tractor)
            {
                _implementIndex = _implements.IndexOf(implement);
            }

            if (notify)
            {
                _hud?.ShowToast("Сцеплено орудие: " + implement.WorkLabel + ". G — отцепить.");
            }
        }

        private void AttachTrailerTo(
            TrailerController trailer,
            VehicleController tractor,
            bool notify)
        {
            if (trailer == null || tractor == null)
            {
                return;
            }

            DetachRearAttachment(tractor, false);
            trailer.AttachTo(tractor);
            if (notify)
            {
                _hud?.ShowToast("Прицеп сцеплен. G — отцепить, P — продать у точки сбыта.");
            }
        }

        private void DetachRearAttachment(VehicleController tractor, bool notify)
        {
            if (tractor == null)
            {
                return;
            }

            bool detached = false;
            TrailerController trailer = FindAttachedTrailer(tractor);
            if (trailer != null)
            {
                trailer.Detach();
                detached = true;
            }

            ImplementController implement = FindAttachedImplement(tractor);
            if (implement != null)
            {
                if (ReferenceEquals(tractor.Worker, implement))
                {
                    tractor.Worker = null;
                }

                implement.Detach();
                if (tractor == _tractor)
                {
                    _implementIndex = -1;
                }

                detached = true;
            }

            if (detached && notify)
            {
                _hud?.ShowToast("Сцепка снята. G — сцепить снова.");
            }
        }

        public void AttachTrailer()
        {
            if (_trailer != null && _tractor != null)
            {
                AttachTrailerTo(_trailer, _tractor, false);
            }
        }

        public void DetachTrailer()
        {
            _trailer?.Detach();
        }

        public void UnloadCombine()
        {
            if (_active == null || !_combines.Contains(_active))
            {
                _hud?.ShowToast("Выгрузка доступна из комбайна.");
                return;
            }

            CombineHarvester harvester = GetHarvester(_active);
            if (harvester == null)
            {
                return;
            }

            TrailerController nearest = FindNearestTrailer(
                _active.transform.position,
                TrailerUnloadRadius);

            if (nearest == null)
            {
                _hud?.ShowToast("Подъедьте с прицепом ближе к комбайну.");
                return;
            }

            harvester.UnloadTo(nearest);
        }

        public void SellTrailerCargo()
        {
            if (_sellPoint == null)
            {
                return;
            }

            _sellPoint.SellAll();
        }

        public void TeleportVehicle(VehicleController vehicle, Vector3 position, float yaw)
        {
            if (vehicle != null)
            {
                vehicle.Teleport(position, yaw);
            }
        }

        public void PlaceTrailerNear(Vector3 position)
        {
            if (_trailer == null)
            {
                return;
            }

            _trailer.Teleport(position + new Vector3(-4f, 0f, 0f), 0f);
        }

        public bool Purchase(MachineDefinition definition)
        {
            if (definition == null)
            {
                return false;
            }

            if (definition.IsTractor)
            {
                Vector3 position = new Vector3(2f + _tractors.Count * 7f, 0f, -70f);
                return CreateTractor(definition, position, 0f) != null;
            }

            if (definition.IsCombine)
            {
                Vector3 position = new Vector3(-8f - _combines.Count * 10f, 0f, -70f);
                return CreateCombine(definition, position, 0f) != null;
            }

            if (definition.IsTrailer)
            {
                Vector3 position = TrailerParkingPosition(_trailers.Count);
                return CreateTrailer(definition, position, 0f) != null;
            }

            if (definition.IsImplement)
            {
                return CreateImplement(definition.Id, definition) != null;
            }

            return false;
        }

        public int OwnedCount(string machineId)
        {
            if (string.Equals(machineId, "tractor", StringComparison.OrdinalIgnoreCase))
            {
                return _tractors.Count;
            }

            if (string.Equals(machineId, "combine", StringComparison.OrdinalIgnoreCase))
            {
                return _combines.Count;
            }

            if (string.Equals(machineId, "trailer", StringComparison.OrdinalIgnoreCase))
            {
                return _trailers.Count;
            }

            int count = 0;
            for (int i = 0; i < _implementIds.Count; i++)
            {
                if (string.Equals(_implementIds[i], machineId, StringComparison.OrdinalIgnoreCase))
                {
                    count++;
                }
            }

            return count;
        }

        public VehiclesSaveData Capture()
        {
            var data = new VehiclesSaveData();

            for (int i = 0; i < _tractors.Count; i++)
            {
                data.Vehicles.Add(CaptureVehicle(_tractors[i], "tractor", null));
            }

            for (int i = 0; i < _combines.Count; i++)
            {
                CombineHarvester harvester = GetHarvester(_combines[i]);
                data.Vehicles.Add(CaptureVehicle(
                    _combines[i],
                    "combine",
                    harvester != null ? harvester.Tank : null));
            }

            for (int i = 0; i < _trailers.Count; i++)
            {
                data.Vehicles.Add(CaptureTrailer(_trailers[i]));
            }

            data.ImplementIds.AddRange(_implementIds);
            for (int i = 0; i < _implements.Count; i++)
            {
                ImplementController implement = _implements[i];
                if (implement == null)
                {
                    continue;
                }

                int attached = implement.IsAttached && implement.Tractor != null
                    ? _tractors.IndexOf(implement.Tractor)
                    : -1;
                data.Implements.Add(new ImplementSaveData
                {
                    Id = i < _implementIds.Count ? _implementIds[i] : string.Empty,
                    X = implement.transform.position.x,
                    Z = implement.transform.position.z,
                    Yaw = implement.transform.eulerAngles.y,
                    AttachedTractor = attached
                });
            }

            data.SelectedImplementIndex = _implementIndex;
            data.SelectedCropIndex = _cropIndex;

            if (_active != null)
            {
                data.ActiveKind = _tractors.Contains(_active) ? "tractor" : "combine";
                data.ActiveIndex = _tractors.Contains(_active)
                    ? _tractors.IndexOf(_active)
                    : _combines.IndexOf(_active);
            }

            return data;
        }

        private static VehicleSaveData CaptureVehicle(
            VehicleController vehicle,
            string kind,
            CargoHold cargo)
        {
            return new VehicleSaveData
            {
                Kind = kind,
                X = vehicle.transform.position.x,
                Z = vehicle.transform.position.z,
                Yaw = vehicle.transform.eulerAngles.y,
                Fuel = vehicle.FuelL,
                Wear = vehicle.WearPercent,
                AttachedTractor = -1,
                Cargo = cargo != null ? cargo.Capture() : null
            };
        }

        private VehicleSaveData CaptureTrailer(TrailerController trailer)
        {
            int attached = trailer.IsAttached && trailer.Tractor != null
                ? _tractors.IndexOf(trailer.Tractor)
                : -1;

            return new VehicleSaveData
            {
                Kind = "trailer",
                X = trailer.transform.position.x,
                Z = trailer.transform.position.z,
                Yaw = trailer.transform.eulerAngles.y,
                AttachedTractor = attached,
                Cargo = trailer.Cargo != null ? trailer.Cargo.Capture() : new CargoSaveData()
            };
        }

        public bool Restore(VehiclesSaveData data)
        {
            if (data == null)
            {
                return false;
            }

            if (_active != null)
            {
                ExitVehicleInternal(false);
            }

            _catalog ??= MachineCatalog.Load();
            int tractorCount = 0;
            int combineCount = 0;
            int trailerCount = 0;

            if (data.Vehicles != null)
            {
                for (int i = 0; i < data.Vehicles.Count; i++)
                {
                    VehicleSaveData entry = data.Vehicles[i];
                    if (entry == null)
                    {
                        continue;
                    }

                    switch (entry.Kind)
                    {
                        case "tractor":
                            EnsureTractor(tractorCount);
                            ApplyVehicleState(_tractors[tractorCount], entry);
                            tractorCount++;
                            break;

                        case "combine":
                            EnsureCombine(combineCount);
                            ApplyVehicleState(_combines[combineCount], entry);
                            CombineHarvester harvester = GetHarvester(_combines[combineCount]);
                            harvester?.Tank.Restore(entry.Cargo);
                            combineCount++;
                            break;

                        case "trailer":
                            EnsureTrailer(trailerCount);
                            if (entry.AttachedTractor >= 0
                                && entry.AttachedTractor < _tractors.Count)
                            {
                                _trailers[trailerCount].Teleport(
                                    new Vector3(entry.X, 0f, entry.Z),
                                    entry.Yaw);
                            }
                            else
                            {
                                // Parked trailers always return to the safe yard
                                // parking spot, never to a stale saved pose that can
                                // end up jammed against the fence. The hitch is kept
                                // turned to the left side (rotated -90 degrees).
                                _trailers[trailerCount].Teleport(
                                    TrailerParkingPosition(trailerCount),
                                    0f);
                                _trailers[trailerCount].RotateYaw(-90f);
                            }

                            _trailers[trailerCount].Cargo.Restore(entry.Cargo);
                            trailerCount++;
                            break;
                    }
                }
            }

            TrimTractors(Mathf.Max(1, tractorCount));
            TrimCombines(combineCount);
            TrimTrailers(trailerCount);
            RefreshPrimaryRefs();

            if (data.Vehicles != null)
            {
                int trailerIndex = 0;
                for (int i = 0; i < data.Vehicles.Count; i++)
                {
                    VehicleSaveData entry = data.Vehicles[i];
                    if (entry == null || entry.Kind != "trailer")
                    {
                        continue;
                    }

                    if (entry.AttachedTractor >= 0
                        && entry.AttachedTractor < _tractors.Count
                        && trailerIndex < _trailers.Count)
                    {
                        _trailers[trailerIndex].AttachTo(_tractors[entry.AttachedTractor]);
                    }

                    trailerIndex++;
                }
            }

            RebuildImplements(data.ImplementIds, data.Implements, data.SelectedImplementIndex);

            if (_crops != null && _crops.Count > 0)
            {
                _cropIndex = Mathf.Clamp(data.SelectedCropIndex, 0, _crops.Count - 1);
            }

            if (data.ActiveKind == "tractor"
                && data.ActiveIndex >= 0
                && data.ActiveIndex < _tractors.Count)
            {
                EnterInternal(_tractors[data.ActiveIndex], false);
            }
            else if (data.ActiveKind == "combine"
                     && data.ActiveIndex >= 0
                     && data.ActiveIndex < _combines.Count)
            {
                EnterInternal(_combines[data.ActiveIndex], false);
            }
            else if (_player != null)
            {
                _player.gameObject.SetActive(true);
                _cameraRig?.SetTarget(_player.transform);
                if (_interaction != null)
                {
                    _interaction.enabled = true;
                }
            }

            return true;
        }

        private void ApplyVehicleState(VehicleController vehicle, VehicleSaveData entry)
        {
            if (vehicle == null)
            {
                return;
            }

            vehicle.Teleport(new Vector3(entry.X, 0f, entry.Z), entry.Yaw);
            vehicle.RestoreState(entry.Fuel, entry.Wear);
        }

        private void EnsureTractor(int index)
        {
            while (_tractors.Count <= index)
            {
                Vector3 position = new Vector3(2f + _tractors.Count * 7f, 0f, -70f);
                CreateTractor(GetDefinition("tractor"), position, 0f);
            }
        }

        private void EnsureCombine(int index)
        {
            while (_combines.Count <= index)
            {
                Vector3 position = new Vector3(-8f - _combines.Count * 10f, 0f, -70f);
                CreateCombine(GetDefinition("combine"), position, 0f);
            }
        }

        private void EnsureTrailer(int index)
        {
            while (_trailers.Count <= index)
            {
                CreateTrailer(GetDefinition("trailer"), TrailerParkingPosition(_trailers.Count), 0f);
            }
        }

        private void TrimTractors(int keep)
        {
            while (_tractors.Count > keep)
            {
                int last = _tractors.Count - 1;
                VehicleController vehicle = _tractors[last];
                _tractors.RemoveAt(last);
                if (_active == vehicle)
                {
                    ExitVehicleInternal(false);
                }

                RuntimeUtility.Destroy(vehicle != null ? vehicle.gameObject : null);
            }
        }

        private void TrimCombines(int keep)
        {
            while (_combines.Count > keep)
            {
                int last = _combines.Count - 1;
                VehicleController vehicle = _combines[last];
                _combines.RemoveAt(last);
                _harvesters.Remove(vehicle);
                if (_active == vehicle)
                {
                    ExitVehicleInternal(false);
                }

                RuntimeUtility.Destroy(vehicle != null ? vehicle.gameObject : null);
            }
        }

        private void TrimTrailers(int keep)
        {
            while (_trailers.Count > keep)
            {
                int last = _trailers.Count - 1;
                TrailerController trailer = _trailers[last];
                _trailers.RemoveAt(last);
                if (_sellPoint != null && trailer != null)
                {
                    _sellPoint.UnregisterExternalCargo(trailer.Cargo);
                }

                RuntimeUtility.Destroy(trailer != null ? trailer.gameObject : null);
            }
        }

        private void RebuildImplements(
            List<string> ids,
            List<ImplementSaveData> states,
            int legacyAttachedIndex)
        {
            if (_tractor == null)
            {
                return;
            }

            _implementIndex = -1;
            for (int i = 0; i < _tractors.Count; i++)
            {
                if (_tractors[i] != null)
                {
                    _tractors[i].Worker = null;
                }
            }

            for (int i = 0; i < _implements.Count; i++)
            {
                ImplementController implement = _implements[i];
                if (implement != null)
                {
                    implement.gameObject.SetActive(false);
                    RuntimeUtility.Destroy(implement.gameObject);
                }
            }

            _implements.Clear();
            _implementIds.Clear();

            if (ids != null && ids.Count > 0)
            {
                for (int i = 0; i < ids.Count; i++)
                {
                    MachineDefinition definition = _catalog != null ? _catalog.Get(ids[i]) : null;
                    if (definition == null)
                    {
                        continue;
                    }

                    ImplementSaveData state = i < (states != null ? states.Count : 0)
                        ? states[i]
                        : null;

                    ImplementController implement = state != null
                        ? CreateImplementAt(
                            ids[i],
                            definition,
                            state.AttachedTractor >= 0
                                ? new Vector3(state.X, 0f, state.Z)
                                : ImplementParkingPosition(_implements.Count),
                            state.Yaw)
                        : CreateImplement(ids[i], definition);

                    if (implement != null && state != null
                        && state.AttachedTractor >= 0
                        && state.AttachedTractor < _tractors.Count)
                    {
                        TrailerController trailer = FindAttachedTrailer(_tractors[state.AttachedTractor]);
                        trailer?.Detach();
                        implement.AttachTo(_tractors[state.AttachedTractor]);
                        if (_tractors[state.AttachedTractor] == _tractor)
                        {
                            _tractor.Worker = implement;
                            _implementIndex = _implements.IndexOf(implement);
                        }
                    }
                }
            }

            if (_implements.Count == 0)
            {
                CreateStarterImplements();
            }

            // Old saves only stored an index; keep that implement hitched.
            if ((states == null || states.Count == 0)
                && legacyAttachedIndex >= 0
                && legacyAttachedIndex < _implements.Count)
            {
                AttachImplementTo(_implements[legacyAttachedIndex], _tractor, false);
            }
        }

        private void RefreshPrimaryRefs()
        {
            _tractor = _tractors.Count > 0 ? _tractors[0] : null;
            _combine = _combines.Count > 0 ? _combines[0] : null;
            _trailer = _trailers.Count > 0 ? _trailers[0] : null;

            if (_tractor != null)
            {
                _tractor.Worker = FindAttachedImplement(_tractor);
            }
        }

        public string FootPrompt
        {
            get
            {
                if (_active != null)
                {
                    return null;
                }

                VehicleController nearest = FindNearestVehicle(EnterRadius);
                if (nearest == null)
                {
                    return null;
                }

                return "F — сесть в " + nearest.DisplayName + "\nX — заправить и отремонтировать";
            }
        }

        public string HudText
        {
            get
            {
                if (_active == null)
                {
                    return string.Empty;
                }

                var builder = new StringBuilder();
                builder.AppendLine("ТЕХНИКА");
                builder.Append("<color=#F2C63D>");
                builder.Append(_active.DisplayName);
                builder.AppendLine("</color>");
                builder.Append("Скорость: ");
                builder.Append(Mathf.RoundToInt(_active.SpeedKmh));
                builder.AppendLine(" км/ч");
                builder.Append("Топливо: ");
                builder.AppendLine(_active.FuelText);
                builder.Append("Износ: ");
                builder.AppendLine(_active.WearText);

                if (_active == _tractor)
                {
                    ImplementController implement = ActiveImplement;
                    if (implement != null)
                    {
                        builder.AppendLine(implement.Describe());
                    }

                    CropDefinition crop = SelectedCrop;
                    builder.Append("Культура: <b>");
                    builder.Append(crop != null ? crop.DisplayName : "—");
                    builder.AppendLine("</b> (V)");
                }
                else if (_combines.Contains(_active))
                {
                    CombineHarvester harvester = GetHarvester(_active);
                    if (harvester != null)
                    {
                        builder.Append(harvester.WorkLabel);
                        builder.Append(" · ");
                        builder.AppendLine(harvester.Lowered ? "опущена" : "поднята");
                        builder.Append("Бункер: ");
                        builder.Append(Format.Liters(harvester.Tank.TotalLiters));
                        builder.Append(" / ");
                        builder.AppendLine(Format.Liters(harvester.Tank.CapacityL));
                    }
                }
                else
                {
                    builder.AppendLine("Орудия: основной трактор");
                }

                TrailerController nearbyTrailer = FindNearestTrailer(
                    _active.transform.position,
                    30f) ?? _trailer;

                if (nearbyTrailer != null && nearbyTrailer.Cargo != null)
                {
                    builder.Append("Прицеп: ");
                    builder.Append(nearbyTrailer.Cargo.TotalLiters > 0f
                        ? Format.Liters(nearbyTrailer.Cargo.TotalLiters)
                        : "пуст");
                    builder.Append(" / ");
                    builder.Append(Format.Liters(nearbyTrailer.Cargo.CapacityL));

                    // In the combine the trailer line doubles as the unload
                    // hint: liters alone did not say that U goes to it.
                    CombineHarvester activeHarvester = _combines.Contains(_active)
                        ? GetHarvester(_active)
                        : null;
                    if (activeHarvester != null
                        && activeHarvester.Tank.TotalLiters > 0f
                        && nearbyTrailer.Cargo.FreeLiters > 0.5f)
                    {
                        builder.Append(" · свободно ");
                        builder.Append(Format.Liters(nearbyTrailer.Cargo.FreeLiters));
                        builder.Append(" — U выгрузит бункер в него");
                    }

                    builder.AppendLine();
                }

                builder.AppendLine();
                builder.Append("Space — ");
                builder.Append(_active.Worker != null && _active.Worker.Lowered
                    ? "поднять"
                    : "опустить");

                if (_tractors.Contains(_active))
                {
                    builder.AppendLine("   G — сцепить / отцепить");
                    builder.AppendLine("F — выйти   P — продать");
                    builder.Append("V — культура");
                }
                else
                {
                    builder.AppendLine(_combines.Contains(_active)
                        ? "   U — выгрузить бункер в прицеп"
                        : "   U — выгрузка");
                    builder.Append("F — выйти");
                }

                return builder.ToString();
            }
        }

        public string ContextText
        {
            get
            {
                if (_active == null)
                {
                    return "Техника на ферме";
                }

                if (_sellPoint != null
                    && _trailers.Count > 0
                    && _sellPoint.HasExternalCargoInRange())
                {
                    return "P — продать урожай (~"
                           + Format.Money(_sellPoint.EstimatedValueInRange())
                           + ")\n"
                           + Format.Liters(_sellPoint.ExternalLitersInRange())
                           + " у точки продажи";
                }

                if (_active.Worker != null)
                {
                    return "F — выйти   Space — "
                           + (_active.Worker.Lowered ? "поднять" : "опустить")
                           + (_tractors.Contains(_active)
                               ? "   G — сцепить\n"
                               : "   U — выгрузить в прицеп\n")
                           + _active.Worker.WorkLabel;
                }

                if (!_tractors.Contains(_active))
                {
                    return "F — выйти из техники";
                }

                float hitchDistance = NearestHitchDistance(_active);
                if (hitchDistance < 0f)
                {
                    return "G — сцепить орудие или прицеп\nF — выйти";
                }

                return hitchDistance <= HitchRadius
                    ? "G — сцепить ("
                      + Mathf.RoundToInt(hitchDistance)
                      + " м)\nF — выйти"
                    : "До сцепки "
                      + Mathf.RoundToInt(hitchDistance)
                      + " м\nСдайте назад вплотную — тогда G сцепит";
            }
        }
    }
}
