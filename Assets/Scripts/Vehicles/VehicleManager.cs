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
        // Stage 9 balance: grain sells for ~1 руб./л, so 35 руб./л diesel
        // cost several harvests per refuel. At 6 руб./л fuel stays near 5% of
        // crop revenue; see PROGRESS.md, section 17.11.
        private const float DieselPricePerLiter = 6f;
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
        private PlayerVisual _playerVisual;
        private CameraRig _cameraRig;
        private FieldManager _fields;
        private FieldInteraction _interaction;
        private SellPoint _sellPoint;
        private List<SellPoint> _salesPoints;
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

        // Visual of the model created by the most recent CreateVehicle call.
        private GameObject _lastVisual;
        private readonly List<ImplementController> _implements = new List<ImplementController>(4);
        private readonly List<string> _implementIds = new List<string>(4);
        private int _implementIndex;
        private VehicleController _active;
        private int _cropIndex;
        private float _lastPushToastAt = -10f;

        public VehicleController Car { get; private set; }
        public VehicleController Tractor => _tractor;
        public VehicleController Combine => _combine;
        public TrailerController Trailer => _trailer;
        public IReadOnlyList<VehicleController> Tractors => _tractors;
        public IReadOnlyList<VehicleController> Combines => _combines;
        public IReadOnlyList<TrailerController> Trailers => _trailers;
        public IReadOnlyList<ImplementController> Implements => _implements;
        public VehicleController ActiveVehicle => _active;
        public bool IsDriving => _active != null;
        public int HangarCount => ShopArea.Bays.Length;
        public int ClearHangarCount => ShopArea.CountClearBays();
        public int SelectedImplementIndex => _implementIndex;
        public int SelectedCropIndex => _cropIndex;
        public Vector3 LastExitVehiclePosition { get; private set; }
        public Vector3 LastExitPlayerPosition { get; private set; }
        public bool LastExitWasFallback { get; private set; }

        /// <summary>
        /// True while the farmer model is seated inside a machine. The player
        /// object stays active and visible, but its controller is switched off
        /// and the model rides along with the vehicle.
        /// </summary>
        public bool PlayerSeated { get; private set; }

        /// <summary>World-space cushion point used by the last boarding, for checks.</summary>
        public Vector3 LastSeatWorldPosition { get; private set; }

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
            _playerVisual = _player != null
                ? _player.GetComponentInChildren<PlayerVisual>(true)
                : null;
            _cameraRig = context.Camera;
            _fields = context.Fields;
            _interaction = context.Interaction;
            _sellPoint = context.SellPoint;
            _salesPoints = context.SellPoints;
            _vehiclesRoot = transform;
            _catalog = MachineCatalog.Load();

            _tractor = CreateTractor(
                GetDefinition("tractor"),
                new Vector3(56f, 0f, -89f),
                0f);

            CreateStarterImplements();

            _combine = CreateCombine(
                GetDefinition("combine"),
                new Vector3(69f, 0f, -89f),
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
            CreateHarvester(vehicle, definition, _lastVisual);
            return vehicle;
        }

        private TrailerController CreateTrailer(
            MachineDefinition definition,
            Vector3 position,
            float yaw,
            bool rotateParked = true)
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

            // Parked yard trailers keep the hitch turned to the left side: the
            // earlier +90 degree turn pointed it the wrong way, so the parked
            // yaw is now -90 degrees (the requested 180 degree flip). A trailer
            // delivered into a shop bay keeps its spawn yaw so it can be driven
            // straight out through the open front.
            if (rotateParked)
            {
                trailer.RotateYaw(-90f);
            }

            if (_salesPoints != null && _salesPoints.Count > 0)
            {
                for (int i = 0; i < _salesPoints.Count; i++)
                {
                    _salesPoints[i]?.RegisterExternalCargo(trailer.Cargo, trailer.transform);
                }
            }
            else if (_sellPoint != null)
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
            // Remembered for the combine only: CreateHarvester needs the model
            // bounds to hinge the unloading auger on the grain tank.
            _lastVisual = visual;

            // Tier colour is applied before the wheel rig is built so the
            // extracted spokes pick up the painted material too.
            MachinePaint.Apply(visual, definition.PaintHex);

            var vehicle = root.AddComponent<VehicleController>();
            vehicle.Initialize(
                definition.DisplayName,
                definition.MaxForward,
                definition.MaxReverse,
                definition.Acceleration,
                definition.TurnRate,
                definition.FuelCapacityL,
                definition.FuelL);
            vehicle.SetMachineId(definition.Id);

            MassBody.Attach(root, definition.EffectiveMassKg, false, false);
            var shove = root.AddComponent<MachineShove>();
            shove.Configure();
            VehicleWheelVisual.AttachToVehicle(vehicle, visual, definition.Id);
            VehicleLights.Attach(vehicle, visual);

            // The chassis box built from the model bounds also drives the road
            // sweep, so each machine stops at obstacles with its own length
            // instead of one shared probe (a combine rear used to clip fences).
            BoxCollider chassis = root.GetComponent<BoxCollider>();
            if (chassis != null)
            {
                vehicle.ConfigureBody(chassis.center, chassis.size * 0.5f);
            }

            vehicle.OnBlocked += message => _hud?.ShowToast(message);
            vehicle.OnImpact += wear =>
                _hud?.ShowToast("Удар! Износ +" + Format.Decimal(wear, 1) + "%");
            vehicle.OnFuelEmpty += () =>
                _hud?.ShowToast("Топливо закончилось. Обслужите " + vehicle.DisplayName + " на СТО (X).");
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
            // Every crash that costs wear also makes a noise; the sound service
            // scales it by the damage so a scrape stays quiet.
            vehicle.OnImpact += wear => (Game.Context?.Audio)?.PlayImpact(wear);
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

            visual = ModelLibrary.Attach(modelPath, root.transform);

            if (visual != null)
            {
                visual.name = name + " Visual";

                Bounds bounds = ModelLibrary.CalculateBounds(visual);
                var box = root.AddComponent<BoxCollider>();
                box.center = root.transform.InverseTransformPoint(bounds.center);
                // Keep only a tiny skin inside the visual bounds. The old
                // 80%/90% hull let the trailer sides and ends visibly sink
                // into walls while physics considered it clear. Y stays a
                // little tighter so the box never scrapes the ground.
                box.size = new Vector3(
                    Mathf.Max(0.6f, bounds.size.x - 0.04f),
                    Mathf.Max(0.6f, bounds.size.y * 0.82f),
                    Mathf.Max(0.6f, bounds.size.z - 0.04f));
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
            return new Vector3(81f + column * 7f, 0f, -89f - row * 5f);
        }

        private static Vector3 TrailerParkingPosition(int index)
        {
            return new Vector3(56f + Mathf.Max(0, index) * 7f, 0f, -78f);
        }

        private void CreateHarvester(
            VehicleController combine,
            MachineDefinition definition,
            GameObject combineVisual)
        {
            if (combine == null || definition == null)
            {
                return;
            }

            float workingWidth = definition.WorkingWidth > 0.5f
                ? definition.WorkingWidth
                : 6f;

            var headerRoot = new GameObject("Combine Header");
            headerRoot.transform.SetParent(combine.transform, false);
            headerRoot.transform.localPosition = new Vector3(0f, 0f, 0.1f);

            // The base header model is 6 m wide; wider tiers scale the whole
            // header along X so the cutter, the reel and the collider grow
            // together with the working width.
            float headerScale = workingWidth / 6f;
            headerRoot.transform.localScale = new Vector3(headerScale, 1f, 1f);

            GameObject headerVisual = ModelLibrary.Attach("Models/Vehicles/CombineHeader", headerRoot.transform);
            if (headerVisual != null)
            {
                headerVisual.name = "Combine Header Visual";
                MachinePaint.Apply(headerVisual, definition.PaintHex);
            }

            // The header is 6 m wide and hangs in front of the chassis, so it
            // needs its own real collider. VehicleController sweeps this box
            // before each drive step, which stops the combine before the
            // header clips through fences, trees or a crate.
            var headerCollider = headerRoot.AddComponent<BoxCollider>();
            // Measure mesh corners in header space. World bounds already include yaw and tier scale.
            Bounds headerBounds = default;
            bool measured = false;
            foreach (Renderer part in headerRoot.GetComponentsInChildren<Renderer>(true))
            {
                Matrix4x4 toHeader = headerRoot.transform.worldToLocalMatrix * part.localToWorldMatrix;
                Bounds mesh = part.localBounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = toHeader.MultiplyPoint3x4(new Vector3(
                        (i & 1) == 0 ? mesh.min.x : mesh.max.x,
                        (i & 2) == 0 ? mesh.min.y : mesh.max.y,
                        (i & 4) == 0 ? mesh.min.z : mesh.max.z));
                    if (!measured) headerBounds = new Bounds(corner, Vector3.zero);
                    else headerBounds.Encapsulate(corner);
                    measured = true;
                }
            }

            if (measured && headerBounds.size.sqrMagnitude > 0.01f)
            {
                headerCollider.center = headerBounds.center;
                headerCollider.size = new Vector3(
                    Mathf.Clamp(headerBounds.size.x, 0.1f, 6f),
                    headerBounds.size.y * 0.9f,
                    headerBounds.size.z);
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
                definition.CapacityL > 0f ? definition.CapacityL : 5000f,
                headerCollider.size.x * headerScale,
                measured ? headerRoot.transform.localPosition.z + headerCollider.center.z : definition.WorkOffset);

            // The auger starts folded along the body and swings out on unload.
            var auger = GrainAuger.Attach(combine, combineVisual);
            harvester.SetAuger(auger);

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
                    // Inside the service station the same key opens the
                    // detailed panel instead of the quick field service.
                    ServiceStation station = _context != null ? _context.ServiceStation : null;
                    if (station == null || !station.IsInRange(_player.transform.position))
                    {
                        TryServiceNearest();
                    }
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

            if (Input.GetKeyDown(KeyCode.X))
            {
                ServiceStation station = _context != null ? _context.ServiceStation : null;
                if (station != null && station.IsInRange(_active.transform.position))
                {
                    Service(_active);
                }
                else
                {
                    _hud?.ShowToast("Заправка и ремонт — на СТО у фермы (жёлтая площадка).");
                }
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

            // Seat the farmer model in the cab instead of hiding the player
            // object: the model stays visible and rides along with the machine.
            SeatPlayer(_active);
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

            if (fallback) chosen.y = 0.2f;
            chosen = WorldBounds.Clamp(chosen);
            LastExitVehiclePosition = vehiclePosition;
            LastExitPlayerPosition = chosen;
            LastExitWasFallback = fallback;

            _active = null;

            StandPlayerOnGround(chosen, vehicle.transform.eulerAngles.y);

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

        /// <summary>
        /// Parks the farmer model inside the machine cab. The player object
        /// stays active so his model keeps rendering instead of vanishing;
        /// only the walking controller goes to sleep while he is a passenger.
        /// The pelvis, not the model pivot, is aligned with the seat cushion.
        /// </summary>
        private void SeatPlayer(VehicleController vehicle)
        {
            if (_player == null || vehicle == null)
            {
                return;
            }

            if (_playerVisual == null)
            {
                _playerVisual = _player.GetComponentInChildren<PlayerVisual>(true);
            }

            CharacterController controller = _player.GetComponent<CharacterController>();
            if (controller != null)
            {
                controller.enabled = false;
            }

            _player.ResetMotion();
            _player.enabled = false;
            _player.gameObject.SetActive(true);

            // Prefer the real seat node from the model; the chassis fallback
            // keeps the combine (whose FBX has no separate seat) usable.
            Vector3 seat = FindSeatTop(vehicle);
            LastSeatWorldPosition = seat;

            _player.transform.SetParent(vehicle.transform, false);
            _player.transform.localRotation = Quaternion.identity;
            _player.transform.localScale = Vector3.one;
            _player.transform.localPosition = vehicle.transform.InverseTransformPoint(seat);

            if (_playerVisual != null)
            {
                _playerVisual.SetSeated(true);

                // The seated pose folds the legs, so the old feet-pivot
                // placement left the farmer hovering above the cushion.
                Vector3 hipOffset = _playerVisual.HipsPosition - _player.transform.position;
                _player.transform.position = seat
                    + vehicle.transform.up * _playerVisual.HipsAboveSeatMeters
                    - hipOffset;
            }

            // Closed cabs use opaque glass. The seated rig can otherwise poke through it.
            if (vehicle == Car || vehicle.GetComponent<CombineHarvester>() != null)
                _player.gameObject.SetActive(false);
            PlayerSeated = true;
        }

        /// <summary>
        /// Finds the top of the driver's cushion in world space. The tractor
        /// model names its cushion "Operator seat"; other machines fall back
        /// to the middle of the chassis, which is where their cab floor is.
        /// </summary>
        private static Vector3 FindSeatTop(VehicleController vehicle)
        {
            Transform[] parts = vehicle.GetComponentsInChildren<Transform>(true);
            Transform seat = null;

            for (int i = 0; i < parts.Length; i++)
            {
                string partName = parts[i].name;
                if (partName.StartsWith("Operator seat", StringComparison.OrdinalIgnoreCase))
                {
                    seat = parts[i];
                    break;
                }
            }

            if (seat == null)
            {
                for (int i = 0; i < parts.Length; i++)
                {
                    string partName = parts[i].name;
                    if (partName.StartsWith("Seat", StringComparison.OrdinalIgnoreCase)
                        && partName.IndexOf("back", StringComparison.OrdinalIgnoreCase) < 0
                        && partName.IndexOf("pedestal", StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        seat = parts[i];
                        break;
                    }
                }
            }

            if (seat != null)
            {
                Renderer renderer = seat.GetComponent<Renderer>();
                if (renderer != null)
                {
                    Bounds bounds = renderer.bounds;
                    return new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
                }

                return seat.position + vehicle.transform.up * 0.45f;
            }

            // The combine has no seat node: its cab is baked into the body
            // mesh, but the glass submesh marks the cabin. Seat the driver
            // just above the bottom of the glass, near its rear edge.
            if (TryFindGlassCab(vehicle, out Vector3 cabSeat))
            {
                return cabSeat;
            }

            // Safety net for builds where the FBX mesh is not readable: the
            // combine cab always sits at this local offset in its model.
            if (vehicle.GetComponent<CombineHarvester>() != null)
            {
                return vehicle.transform.TransformPoint(new Vector3(0f, 2.05f, 1.25f));
            }

            BoxCollider chassis = vehicle.GetComponent<BoxCollider>();
            if (chassis != null)
            {
                return vehicle.transform.TransformPoint(new Vector3(
                    chassis.center.x,
                    chassis.center.y,
                    chassis.center.z - chassis.size.z * 0.1f));
            }

            return vehicle.transform.position + Vector3.up * 1.1f - vehicle.transform.forward * 0.25f;
        }

        /// <summary>
        /// Builds a seat point from the glass submesh of a baked cab mesh.
        /// Only used when a machine has no named seat transform (the combine).
        /// </summary>
        private static bool TryFindGlassCab(VehicleController vehicle, out Vector3 seat)
        {
            seat = Vector3.zero;
            MeshFilter[] filters = vehicle.GetComponentsInChildren<MeshFilter>(true);

            for (int f = 0; f < filters.Length; f++)
            {
                Mesh mesh = filters[f].sharedMesh;
                MeshRenderer renderer = filters[f].GetComponent<MeshRenderer>();
                if (mesh == null || renderer == null || !mesh.isReadable)
                {
                    continue;
                }

                Material[] materials = renderer.sharedMaterials;
                int submeshCount = Mathf.Min(mesh.subMeshCount, materials.Length);
                for (int submesh = 0; submesh < submeshCount; submesh++)
                {
                    Material material = materials[submesh];
                    if (material == null
                        || material.name.IndexOf("Glass", StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        continue;
                    }

                    int[] triangles = mesh.GetTriangles(submesh);
                    if (triangles.Length == 0)
                    {
                        continue;
                    }

                    Vector3[] vertices = mesh.vertices;
                    Bounds bounds = new Bounds(
                        filters[f].transform.TransformPoint(vertices[triangles[0]]),
                        Vector3.zero);

                    for (int i = 1; i < triangles.Length; i++)
                    {
                        bounds.Encapsulate(
                            filters[f].transform.TransformPoint(vertices[triangles[i]]));
                    }

                    seat = new Vector3(
                        bounds.center.x,
                        bounds.min.y + bounds.size.y * 0.2f,
                        bounds.center.z - bounds.size.z * 0.15f);
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Returns the farmer to his own feet: unhooks the model from the
        /// machine, places it on the ground and re-enables the controller.
        /// </summary>
        private void StandPlayerOnGround(Vector3 position, float yaw)
        {
            if (_player == null)
            {
                return;
            }

            CharacterController controller = _player.GetComponent<CharacterController>();
            if (controller != null)
            {
                controller.enabled = false;
            }

            _player.transform.SetParent(_context != null ? _context.Root : null, true);
            _player.transform.localScale = Vector3.one;
            _player.gameObject.SetActive(true);
            _player.transform.position = position;
            _player.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            _player.ResetMotion();
            _player.enabled = true;

            if (controller != null)
            {
                controller.enabled = true;
            }

            _playerVisual?.SetSeated(false);
            PlayerSeated = false;
        }

        private static void SampleGround(ref Vector3 position)
        {
            if (Physics.Raycast(
                    position + Vector3.up * 0.5f,
                    Vector3.down,
                    out RaycastHit hit,
                    1f,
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

            Consider(Car);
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

        public int GetServiceCost(VehicleController vehicle)
        {
            return vehicle != null
                ? vehicle.GetServiceCost(DieselPricePerLiter, RepairCostPerPercent)
                : 0;
        }

        public int GetRefuelCost(VehicleController vehicle)
        {
            if (vehicle == null)
            {
                return 0;
            }

            float missingFuel = Mathf.Max(0f, vehicle.FuelCapacityL - vehicle.FuelL);
            return Mathf.CeilToInt(missingFuel * DieselPricePerLiter);
        }

        public int GetRepairCost(VehicleController vehicle)
        {
            return vehicle != null
                ? Mathf.CeilToInt(vehicle.WearPercent * RepairCostPerPercent)
                : 0;
        }

        /// <summary>
        /// Refuels one machine at the service station. Only the missing litres
        /// are billed, so topping up a nearly full tank stays cheap.
        /// </summary>
        public bool RefuelAtStation(VehicleController vehicle, bool notify = true)
        {
            if (vehicle == null)
            {
                return false;
            }

            int cost = GetRefuelCost(vehicle);
            if (cost <= 0)
            {
                if (notify)
                {
                    _hud?.ShowToast("Бак уже полный.");
                    _context?.Audio?.PlayError();
                }

                return false;
            }

            if (_wallet != null && !_wallet.Spend(cost))
            {
                if (notify)
                {
                    _hud?.ShowToast("Недостаточно денег на заправку: " + Format.Money(cost));
                    _context?.Audio?.PlayError();
                }

                return false;
            }

            vehicle.Refuel();
            _context?.Finance?.Expense(FinanceCategory.Fuel, cost);
            if (notify)
            {
                _hud?.ShowToast("Заправка " + vehicle.DisplayName + ": -" + Format.Money(cost));
                _context?.Audio?.PlayService();
            }

            return true;
        }

        /// <summary>Repairs wear only; fuel is billed separately.</summary>
        public bool RepairAtStation(VehicleController vehicle, bool notify = true)
        {
            if (vehicle == null)
            {
                return false;
            }

            int cost = GetRepairCost(vehicle);
            if (cost <= 0)
            {
                if (notify)
                {
                    _hud?.ShowToast("Ремонт не требуется.");
                    _context?.Audio?.PlayError();
                }

                return false;
            }

            if (_wallet != null && !_wallet.Spend(cost))
            {
                if (notify)
                {
                    _hud?.ShowToast("Недостаточно денег на ремонт: " + Format.Money(cost));
                    _context?.Audio?.PlayError();
                }

                return false;
            }

            vehicle.Repair();
            _context?.Finance?.Expense(FinanceCategory.Service, cost);
            if (notify)
            {
                _hud?.ShowToast("Ремонт " + vehicle.DisplayName + ": -" + Format.Money(cost));
                _context?.Audio?.PlayService();
            }

            return true;
        }

        /// <summary>Full refuel and repair in one transaction.</summary>
        public bool ServiceAtStation(VehicleController vehicle, bool notify = true)
        {
            if (vehicle == null)
            {
                return false;
            }

            if (!vehicle.NeedsService)
            {
                if (notify)
                {
                    _hud?.ShowToast("Техника в порядке.");
                    _context?.Audio?.PlayError();
                }

                return false;
            }

            int cost = GetServiceCost(vehicle);
            int fuelCost = GetRefuelCost(vehicle);
            int fuelPart = Mathf.Min(cost, fuelCost);
            if (_wallet != null && !_wallet.Spend(cost))
            {
                if (notify)
                {
                    _hud?.ShowToast("Недостаточно денег на обслуживание: " + Format.Money(cost));
                    _context?.Audio?.PlayError();
                }

                return false;
            }

            vehicle.Refuel();
            vehicle.Repair();
            _context?.Finance?.Expense(FinanceCategory.Fuel, fuelPart);
            _context?.Finance?.Expense(FinanceCategory.Service, Mathf.Max(0, cost - fuelPart));
            if (notify)
            {
                _hud?.ShowToast("Обслуживание " + vehicle.DisplayName + ": -" + Format.Money(cost));
                _context?.Audio?.PlayService();
            }

            return true;
        }

        public bool Service(VehicleController vehicle)
        {
            return ServiceAtStation(vehicle, true);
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
                _context?.Audio?.PlayError();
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
                _context?.Audio?.PlayError();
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
                _context?.Audio?.PlayConfirm();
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
                _context?.Audio?.PlayConfirm();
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
                _context?.Audio?.PlayConfirm();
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
            SellPoint point = FindNearestSalesPoint();
            if (point == null)
            {
                _hud?.ShowToast("Подъедьте к точке продажи: ферма, элеватор или мельница.");
                _context?.Audio?.PlayError();
                return;
            }

            point.SellAll();
        }

        private SellPoint FindNearestSalesPoint()
        {
            GameContext context = _context != null ? _context : Game.Context;
            if (context == null)
            {
                return null;
            }

            Vector3 position = _active != null
                ? _active.transform.position
                : _tractor != null
                    ? _tractor.transform.position
                    : Vector3.zero;
            return context.FindSalesPoint(position, 2f);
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

        /// <summary>
        /// Delivers a bought machine into the first hangar bay whose whole
        /// clear volume is empty. No bay is reserved and money is charged by
        /// ShopSystem only after this method succeeds, so a blocked yard can
        /// never swallow a purchase or stack machines on top of each other.
        /// </summary>
        public bool Purchase(MachineDefinition definition, out string failureReason)
        {
            failureReason = null;
            if (definition == null)
            {
                failureReason = "Такая техника не продаётся.";
                return false;
            }

            if (OwnedCount(definition.Id) > 0)
            {
                failureReason = "Эта модель уже есть на ферме.";
                return false;
            }

            if (!TryFindClearHangar(out HangarBay bay))
            {
                failureReason = HangarCount <= 0
                    ? "Площадка доставки техники недоступна."
                    : "Нет свободного ангара: освободите один из "
                      + HangarCount
                      + " ангаров и повторите покупку.";
                return false;
            }

            if (definition.Id == MachineCatalog.Lamba)
            {
                var car = CreateVehicle(definition, "Lamba", bay.SpawnPosition, bay.Yaw);
                if (!ValidateBaySpawn(bay, car.gameObject))
                {
                    RuntimeUtility.Destroy(car.gameObject);
                    failureReason = "Освободите ангар для суперкара.";
                    return false;
                }
                Car = car;
                return true;
            }

            if (definition.IsTractor)
            {
                VehicleController vehicle = CreateTractor(definition, bay.SpawnPosition, bay.Yaw);
                if (ValidateBaySpawn(bay, vehicle != null ? vehicle.gameObject : null))
                {
                    CompleteTradeIn(definition);
                    return true;
                }

                RemoveTractor(vehicle);
                failureReason = "Ангар " + (bay.Index + 1)
                                + " заблокирован. Освободите его и повторите покупку.";
                return false;
            }

            if (definition.IsCombine)
            {
                VehicleController vehicle = CreateCombine(definition, bay.SpawnPosition, bay.Yaw);
                if (ValidateBaySpawn(bay, vehicle != null ? vehicle.gameObject : null))
                {
                    CompleteTradeIn(definition);
                    return true;
                }

                RemoveCombine(vehicle);
                failureReason = "Ангар " + (bay.Index + 1)
                                + " заблокирован. Освободите его и повторите покупку.";
                return false;
            }

            if (definition.IsTrailer)
            {
                TrailerController trailer = CreateTrailer(
                    definition,
                    bay.SpawnPosition,
                    bay.Yaw,
                    false);
                if (ValidateBaySpawn(bay, trailer != null ? trailer.gameObject : null))
                {
                    return true;
                }

                RemoveTrailer(trailer);
                failureReason = "Ангар " + (bay.Index + 1)
                                + " заблокирован. Освободите его и повторите покупку.";
                return false;
            }

            if (definition.IsImplement)
            {
                ImplementController implement = CreateImplementAt(
                    definition.Id,
                    definition,
                    bay.SpawnPosition,
                    bay.Yaw);
                if (ValidateBaySpawn(bay, implement != null ? implement.gameObject : null))
                {
                    return true;
                }

                RemoveImplement(implement);
                failureReason = "Ангар " + (bay.Index + 1)
                                + " заблокирован. Освободите его и повторите покупку.";
                return false;
            }

            failureReason = "Не удалось купить " + definition.DisplayName + ".";
            return false;
        }

        /// <summary>Half of the traded machine's list price goes back to the wallet.</summary>
        private const float TradeInRefundRate = 0.5f;

        private VehicleController FindMachineById(string machineId)
        {
            if (string.IsNullOrEmpty(machineId))
            {
                return null;
            }

            for (int i = 0; i < _tractors.Count; i++)
            {
                VehicleController tractor = _tractors[i];
                if (tractor != null
                    && string.Equals(tractor.MachineId, machineId, StringComparison.OrdinalIgnoreCase))
                {
                    return tractor;
                }
            }

            for (int i = 0; i < _combines.Count; i++)
            {
                VehicleController combine = _combines[i];
                if (combine != null
                    && string.Equals(combine.MachineId, machineId, StringComparison.OrdinalIgnoreCase))
                {
                    return combine;
                }
            }

            return null;
        }

        private int TradeInValue(string machineId)
        {
            MachineDefinition definition = _catalog != null ? _catalog.Get(machineId) : null;
            return definition != null
                ? Mathf.RoundToInt(definition.Price * TradeInRefundRate)
                : 0;
        }

        private string MachineDisplayName(string machineId)
        {
            MachineDefinition definition = _catalog != null ? _catalog.Get(machineId) : null;
            return definition != null ? definition.DisplayName : machineId;
        }

        private void RemoveMachineById(string machineId)
        {
            VehicleController machine = FindMachineById(machineId);
            if (machine == null)
            {
                return;
            }

            if (_tractors.Contains(machine))
            {
                RemoveTractor(machine);
            }
            else if (_combines.Contains(machine))
            {
                RemoveCombine(machine);
            }
        }

        // Keep the old machine until delivery has passed all clearance checks.
        private void CompleteTradeIn(MachineDefinition definition)
        {
            string id = definition.ReplacesId;
            if (FindMachineById(id) == null) return;
            RemoveMachineById(id);
            RefundTradeIn(TradeInValue(id), MachineDisplayName(id));
        }

        private void RefundTradeIn(int refund, string tradedName)
        {
            if (refund <= 0)
            {
                return;
            }

            _wallet?.Add(refund);
            _context?.Finance?.Income(FinanceCategory.Machinery, refund);
            _hud?.ShowToast("Сдан " + tradedName + ": +" + Format.Money(refund));
        }

        private static bool TryFindClearHangar(out HangarBay bay)
        {
            HangarBay[] bays = ShopArea.Bays;
            for (int i = 0; i < bays.Length; i++)
            {
                if (ShopArea.IsBayClear(bays[i]))
                {
                    bay = bays[i];
                    return true;
                }
            }

            bay = null;
            return false;
        }

        /// <summary>
        /// Final safety check after spawn: the rest of the bay must still be
        /// empty and the new machine's collider bounds must fit inside it.
        /// </summary>
        private static bool ValidateBaySpawn(HangarBay bay, GameObject spawned)
        {
            if (bay == null || spawned == null)
            {
                return false;
            }

            Physics.SyncTransforms();
            if (!ShopArea.IsBayClear(bay, spawned.transform))
            {
                return false;
            }

            if (!TryGetMachineBounds(spawned, out Bounds bounds))
            {
                return true;
            }

            return ShopArea.FitsInsideBay(bay, bounds);
        }

        private static bool TryGetMachineBounds(GameObject root, out Bounds bounds)
        {
            bounds = default;
            bool hasBounds = false;
            Collider[] colliders = root.GetComponentsInChildren<Collider>(true);

            for (int i = 0; i < colliders.Length; i++)
            {
                Collider collider = colliders[i];
                if (collider == null || collider.isTrigger || !collider.enabled)
                {
                    continue;
                }

                if (!hasBounds)
                {
                    bounds = collider.bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(collider.bounds);
                }
            }

            return hasBounds;
        }

        private void RemoveTractor(VehicleController vehicle)
        {
            if (vehicle == null)
            {
                return;
            }

            if (_active == vehicle)
            {
                ExitVehicleInternal(false);
            }

            _tractors.Remove(vehicle);
            RuntimeUtility.Destroy(vehicle.gameObject);
            RefreshPrimaryRefs();
        }

        private void RemoveCombine(VehicleController vehicle)
        {
            if (vehicle == null)
            {
                return;
            }

            if (_active == vehicle)
            {
                ExitVehicleInternal(false);
            }

            _combines.Remove(vehicle);
            _harvesters.Remove(vehicle);
            RuntimeUtility.Destroy(vehicle.gameObject);
            RefreshPrimaryRefs();
        }

        private void RemoveTrailer(TrailerController trailer)
        {
            if (trailer == null)
            {
                return;
            }

            UnregisterTrailerCargo(trailer);
            _trailers.Remove(trailer);
            RuntimeUtility.Destroy(trailer.gameObject);
            RefreshPrimaryRefs();
        }

        private void UnregisterTrailerCargo(TrailerController trailer)
        {
            if (trailer == null)
            {
                return;
            }

            if (_salesPoints != null && _salesPoints.Count > 0)
            {
                for (int i = 0; i < _salesPoints.Count; i++)
                {
                    _salesPoints[i]?.UnregisterExternalCargo(trailer.Cargo);
                }
            }
            else if (_sellPoint != null)
            {
                _sellPoint.UnregisterExternalCargo(trailer.Cargo);
            }
        }

        private void RemoveImplement(ImplementController implement)
        {
            if (implement == null)
            {
                return;
            }

            int index = _implements.IndexOf(implement);
            if (index >= 0)
            {
                _implements.RemoveAt(index);
                if (index < _implementIds.Count)
                {
                    _implementIds.RemoveAt(index);
                }
            }

            RuntimeUtility.Destroy(implement.gameObject);
            if (_implementIndex >= _implements.Count)
            {
                _implementIndex = -1;
            }
        }

        public int OwnedCount(string machineId)
        {
            if (machineId == MachineCatalog.Lamba) return Car != null ? 1 : 0;
            if (string.IsNullOrEmpty(machineId))
            {
                return 0;
            }

            MachineDefinition definition = _catalog != null ? _catalog.Get(machineId) : null;
            if (definition != null && definition.IsTractor)
            {
                return CountByMachineId(_tractors, machineId);
            }

            if (definition != null && definition.IsCombine)
            {
                return CountByMachineId(_combines, machineId);
            }

            if (definition != null && definition.IsTrailer)
            {
                return _trailers.Count;
            }

            if (definition != null && definition.IsImplement)
            {
                return CountImplementIds(machineId);
            }

            // Fallback for callers without a catalog entry: legacy ids.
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

            return CountImplementIds(machineId);
        }

        private static int CountByMachineId(
            System.Collections.Generic.IReadOnlyList<VehicleController> vehicles,
            string machineId)
        {
            int count = 0;
            for (int i = 0; i < vehicles.Count; i++)
            {
                VehicleController vehicle = vehicles[i];
                if (vehicle != null
                    && string.Equals(vehicle.MachineId, machineId, StringComparison.OrdinalIgnoreCase))
                {
                    count++;
                }
            }

            return count;
        }

        private int CountImplementIds(string machineId)
        {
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

            if (Car != null) data.Vehicles.Add(CaptureVehicle(Car, "car", null));
            data.SelectedImplementIndex = _implementIndex;
            data.SelectedCropIndex = _cropIndex;

            if (_active != null)
            {
                data.ActiveKind = _active == Car ? "car" : _tractors.Contains(_active) ? "tractor" : "combine";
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
                Id = vehicle.MachineId,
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
            bool hasCar = false;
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
                        case "car":
                            if (Car == null)
                                Car = CreateVehicle(GetDefinition(MachineCatalog.Lamba), "Lamba",
                                    new Vector3(entry.X, 0f, entry.Z), 0f);
                            ApplyVehicleState(Car, entry);
                            hasCar = true;
                            break;
                        case "tractor":
                            EnsureTractor(tractorCount, entry.Id);
                            ApplyVehicleState(_tractors[tractorCount], entry);
                            tractorCount++;
                            break;

                        case "combine":
                            EnsureCombine(combineCount, entry.Id);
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

            if (!hasCar && Car != null)
            {
                RuntimeUtility.Destroy(Car.gameObject);
                Car = null;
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

            if (data.ActiveKind == "car" && Car != null)
            {
                EnterInternal(Car, false);
            }
            else if (data.ActiveKind == "tractor"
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
                StandPlayerOnGround(_player.transform.position, _player.transform.eulerAngles.y);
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

        private void EnsureTractor(int index, string id)
        {
            MachineDefinition spec = ResolveDefinition(id, "tractor");
            // A different save slot can have another tier at the same fleet index.
            if (index < _tractors.Count && _tractors[index].MachineId != spec.Id)
            {
                TrimTractors(index);
            }

            if (_tractors.Count == index)
            {
                CreateTractor(spec, ShopArea.Bays[0].SpawnPosition, 0f);
            }
        }

        private void EnsureCombine(int index, string id)
        {
            MachineDefinition spec = ResolveDefinition(id, "combine");
            // A different save slot can have another tier at the same fleet index.
            if (index < _combines.Count && _combines[index].MachineId != spec.Id)
            {
                TrimCombines(index);
            }

            if (_combines.Count == index)
            {
                CreateCombine(spec, ShopArea.Bays[0].SpawnPosition, 0f);
            }
        }

        /// <summary>
        /// Resolves a saved machine id back to its catalog definition. Old
        /// saves have no id and fall back to the base machine of the kind.
        /// </summary>
        private MachineDefinition ResolveDefinition(string id, string fallbackId)
        {
            MachineDefinition definition = !string.IsNullOrEmpty(id) && _catalog != null
                ? _catalog.Get(id)
                : null;
            return definition ?? GetDefinition(fallbackId);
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
                UnregisterTrailerCargo(trailer);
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

                SellPoint salesPoint = FindNearestSalesPoint();
                if (salesPoint != null
                    && _trailers.Count > 0
                    && salesPoint.HasExternalCargoInRange())
                {
                    return "P — продать на точке «" + salesPoint.DisplayName + "» (~"
                           + Format.Money(salesPoint.EstimatedValueInRange())
                           + ")\n"
                           + Format.Liters(salesPoint.ExternalLitersInRange())
                           + " в прицепе у точки";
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
