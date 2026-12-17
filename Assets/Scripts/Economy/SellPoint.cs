using System;
using System.Collections.Generic;
using System.Text;
using Farm3D.Core;
using Farm3D.Fields;
using Farm3D.UI;
using UnityEngine;
using UnityEngine.Rendering;

namespace Farm3D.Economy
{
    /// <summary>
    /// Static description of one sales point: where it stands, how well it
    /// pays and how quickly a large batch pushes its daily price down.
    /// </summary>
    public sealed class SalesPointDefinition
    {
        public string Id { get; }
        public string DisplayName { get; }
        public string ShortName { get; }
        public float X { get; }
        public float Z { get; }
        public float Radius { get; }
        public float PriceMultiplier { get; }
        public float VolumeSoftCapL { get; }
        public float VolumeSensitivity { get; }

        public SalesPointDefinition(
            string id,
            string displayName,
            string shortName,
            float x,
            float z,
            float radius,
            float priceMultiplier,
            float volumeSoftCapL,
            float volumeSensitivity)
        {
            Id = id;
            DisplayName = displayName;
            ShortName = shortName;
            X = x;
            Z = z;
            Radius = Mathf.Clamp(radius, 3f, 20f);
            PriceMultiplier = Mathf.Clamp(priceMultiplier, 0.4f, 1.6f);
            VolumeSoftCapL = Mathf.Max(100f, volumeSoftCapL);
            VolumeSensitivity = Mathf.Clamp01(volumeSensitivity);
        }
    }

    /// <summary>
    /// One grain sales point. The farm pays a balanced price, the elevator
    /// accepts huge batches at a lower base rate and the mill pays the best
    /// spot price but its daily demand is small. Every sale lowers the price
    /// for the rest of the day; the counter resets at midnight.
    /// </summary>
    public sealed class SellPoint : MonoBehaviour
    {
        private Wallet _wallet;
        private CargoHold _cargo;
        private MarketSystem _market;
        private CropDatabase _crops;
        private Transform _player;
        private GameClock _clock;
        private Transform _millBlades;

        private readonly Dictionary<string, float> _soldToday =
            new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);

        private readonly List<CargoHold> _externalCargo = new List<CargoHold>(2);
        private readonly List<Transform> _externalTransforms = new List<Transform>(2);

        public string Id { get; private set; } = "farm";
        public string DisplayName { get; private set; } = "Ферма";
        public string ShortName { get; private set; } = "ФЕРМА";
        public float Radius { get; private set; }
        public float PriceMultiplier { get; private set; }
        public float VolumeSoftCapL { get; private set; }
        public float VolumeSensitivity { get; private set; }
        public bool PlayerInRange { get; private set; }
        public int LastSaleValue { get; private set; }
        public float LastSaleLiters { get; private set; }

        /// <summary>
        /// Raised once per crop lot after a successful sale. The online bridge
        /// listens to this event; exceptions in subscribers never break the
        /// economy transaction itself.
        /// </summary>
        public event Action<string, float, int> Sold;

        /// <summary>
        /// Builds the three-point network used by a new game. Coordinates are
        /// deliberately outside the farm fence so each point has its own
        /// approach and the elevator/mill are a real logistics choice.
        /// </summary>
        public static SalesPointDefinition[] CreateNetwork(GameConfig config)
        {
            float farmX = config != null ? config.SellPointX : 0f;
            float farmZ = config != null ? config.SellPointZ : -85f;
            float farmRadius = config != null ? config.SellPointRadius : 6f;
            float farmMultiplier = config != null ? config.MarketMultiplier : 0.9f;

            return new[]
            {
                new SalesPointDefinition(
                    "farm",
                    "Ферма",
                    "ФЕРМА",
                    farmX,
                    farmZ,
                    farmRadius,
                    farmMultiplier,
                    40000f,
                    0.50f),
                new SalesPointDefinition(
                    "elevator",
                    "Элеватор",
                    "ЭЛЕВАТОР",
                    -42f,
                    -120f,
                    8f,
                    0.84f,
                    120000f,
                    0.25f),
                new SalesPointDefinition(
                    "mill",
                    "Мельница",
                    "МЕЛЬНИЦА",
                    42f,
                    -120f,
                    8f,
                    1.06f,
                    10000f,
                    0.80f)
            };
        }

        public static SellPoint Create(
            Transform parent,
            SalesPointDefinition definition,
            GameConfig config,
            Wallet wallet,
            CargoHold cargo,
            MarketSystem market,
            CropDatabase crops,
            Transform player,
            GameClock clock)
        {
            var go = new GameObject("Sale Point " + definition.DisplayName);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(definition.X, 0f, definition.Z);

            var sellPoint = go.AddComponent<SellPoint>();
            sellPoint.Initialize(definition, config, wallet, cargo, market, crops, player, clock);
            return sellPoint;
        }

        private void Initialize(
            SalesPointDefinition definition,
            GameConfig config,
            Wallet wallet,
            CargoHold cargo,
            MarketSystem market,
            CropDatabase crops,
            Transform player,
            GameClock clock)
        {
            Id = definition.Id;
            DisplayName = definition.DisplayName;
            ShortName = definition.ShortName;
            Radius = definition.Radius;
            PriceMultiplier = definition.PriceMultiplier;
            VolumeSoftCapL = definition.VolumeSoftCapL;
            VolumeSensitivity = definition.VolumeSensitivity;

            _wallet = wallet;
            _cargo = cargo;
            _market = market;
            _crops = crops;
            _player = player;
            _clock = clock;

            if (_clock != null)
            {
                _clock.OnDay += OnDay;
            }

            BuildVisuals(definition);
        }

        private void OnDestroy()
        {
            if (_clock != null)
            {
                _clock.OnDay -= OnDay;
            }
        }

        private void OnDay()
        {
            _soldToday.Clear();
        }

        public float GetSoldToday(string cropId)
        {
            return !string.IsNullOrEmpty(cropId)
                   && _soldToday.TryGetValue(cropId, out float liters)
                ? liters
                : 0f;
        }

        public float TotalSoldToday
        {
            get
            {
                float total = 0f;
                foreach (KeyValuePair<string, float> pair in _soldToday)
                {
                    total += pair.Value;
                }

                return total;
            }
        }

        /// <summary>
        /// Volume factor for the next sale: 1.0 for a fresh counter and a
        /// smooth drop that saturates at VolumeSensitivity for huge batches.
        /// </summary>
        public float GetVolumeFactor(string cropId, float extraLiters = 0f)
        {
            if (VolumeSoftCapL <= 0f || VolumeSensitivity <= 0f)
            {
                return 1f;
            }

            float liters = Mathf.Max(0f, GetSoldToday(cropId)) + Mathf.Max(0f, extraLiters);
            if (liters <= 0.0001f)
            {
                return 1f;
            }

            float saturation = liters / (liters + VolumeSoftCapL);
            return Mathf.Clamp(1f - VolumeSensitivity * saturation, 0.35f, 1f);
        }

        /// <summary>
        /// Price per liter for this point, including the daily volume effect.
        /// extraLiters lets the UI quote a whole trailer at once.
        /// </summary>
        public float GetPricePerLiter(string cropId, float extraLiters = 0f)
        {
            if (_market == null)
            {
                return 0f;
            }

            float multiplier = PriceMultiplier * GetVolumeFactor(cropId, extraLiters);
            return _market.GetSellPricePerLiter(cropId, multiplier);
        }

        public float GetPricePer1000L(string cropId, float extraLiters = 0f)
        {
            return GetPricePerLiter(cropId, extraLiters) * 1000f;
        }

        /// <summary>
        /// First registered external hold (normally the starter trailer).
        /// Kept for compatibility; VehicleManager registers every trailer
        /// with every sales point.
        /// </summary>
        public CargoHold ExternalCargo
        {
            get => _externalCargo.Count > 0 ? _externalCargo[0] : null;
            set
            {
                if (value == null)
                {
                    _externalCargo.Clear();
                    _externalTransforms.Clear();
                    return;
                }

                if (_externalCargo.Count == 0)
                {
                    _externalCargo.Add(value);
                    _externalTransforms.Add(null);
                }
                else
                {
                    _externalCargo[0] = value;
                }
            }
        }

        public Transform ExternalCargoTransform
        {
            get => _externalTransforms.Count > 0 ? _externalTransforms[0] : null;
            set
            {
                if (_externalTransforms.Count > 0)
                {
                    _externalTransforms[0] = value;
                }
                else if (value != null)
                {
                    _externalTransforms.Add(value);
                    _externalCargo.Add(null);
                }
            }
        }

        public void RegisterExternalCargo(CargoHold cargo, Transform cargoTransform)
        {
            if (cargo == null)
            {
                return;
            }

            int index = _externalCargo.IndexOf(cargo);
            if (index >= 0)
            {
                _externalTransforms[index] = cargoTransform;
                return;
            }

            _externalCargo.Add(cargo);
            _externalTransforms.Add(cargoTransform);
        }

        public void UnregisterExternalCargo(CargoHold cargo)
        {
            int index = _externalCargo.IndexOf(cargo);
            if (index < 0)
            {
                return;
            }

            _externalCargo.RemoveAt(index);
            _externalTransforms.RemoveAt(index);
        }

        public bool HasExternalCargoInRange()
        {
            for (int i = 0; i < _externalCargo.Count; i++)
            {
                if (_externalCargo[i] != null
                    && _externalCargo[i].TotalLiters > 0f
                    && ExternalCargoInRange(i))
                {
                    return true;
                }
            }

            return false;
        }

        public float ExternalLitersInRange()
        {
            float liters = 0f;
            for (int i = 0; i < _externalCargo.Count; i++)
            {
                if (_externalCargo[i] != null && ExternalCargoInRange(i))
                {
                    liters += _externalCargo[i].TotalLiters;
                }
            }

            return liters;
        }

        private void BuildVisuals(SalesPointDefinition definition)
        {
            Material padMaterial = definition.Id == "elevator"
                ? Palette.Concrete
                : definition.Id == "mill"
                    ? Palette.Wood
                    : Palette.SellPad;

            var pad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pad.name = "Sale Pad";
            pad.transform.SetParent(transform, false);
            pad.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            float padDiameter = Mathf.Max(12f, Radius * 2.2f);
            pad.transform.localScale = new Vector3(padDiameter, 0.015f, padDiameter);
            var padRenderer = pad.GetComponent<Renderer>();
            padRenderer.sharedMaterial = padMaterial;
            padRenderer.shadowCastingMode = ShadowCastingMode.Off;
            RuntimeUtility.Destroy(pad.GetComponent<Collider>());

            var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
            post.name = "Sign Post";
            post.transform.SetParent(transform, false);
            post.transform.localPosition = new Vector3(-5f, 1.2f, 5f);
            post.transform.localScale = new Vector3(0.25f, 2.4f, 0.25f);
            post.GetComponent<Renderer>().sharedMaterial = Palette.Dark;

            var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
            board.name = "Sign Board";
            board.transform.SetParent(transform, false);
            board.transform.localPosition = new Vector3(-5f, 2.7f, 5f);
            board.transform.localScale = new Vector3(4.6f, 1.4f, 0.18f);
            board.GetComponent<Renderer>().sharedMaterial = padMaterial;

            WorldLabel.Create(
                transform,
                definition.ShortName + " · ×" + Format.Decimal(PriceMultiplier, 2),
                new Vector3(-5f, 4.6f, 5f),
                new Color(0.95f, 0.78f, 0.24f),
                5f);

            if (definition.Id == "elevator")
            {
                BuildSilo(new Vector3(10f, 0f, 3f), 13f, "Elevator Silo A");
                BuildSilo(new Vector3(14f, 0f, -2f), 10f, "Elevator Silo B");
                CreateCube(
                    "Intake Hopper",
                    new Vector3(6.5f, 0.6f, 0.8f),
                    new Vector3(2.4f, 1.2f, 2.4f),
                    Palette.Concrete,
                    false);
            }
            else if (definition.Id == "mill")
            {
                BuildWindmill();
            }
        }

        private void BuildSilo(Vector3 localPosition, float height, string name)
        {
            Vector3 worldPosition = transform.TransformPoint(localPosition);
            GameObject silo = ModelLibrary.Spawn(
                "Models/Silo",
                transform,
                worldPosition,
                0f,
                height,
                true);
            if (silo != null)
            {
                silo.name = name;
                BuildingOcclusionFade.AttachTo(silo);
                return;
            }

            var fallback = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            fallback.name = name;
            fallback.transform.SetParent(transform, false);
            fallback.transform.localPosition = localPosition + Vector3.up * (height * 0.5f);
            fallback.transform.localScale = new Vector3(4f, height * 0.5f, 4f);
            fallback.GetComponent<Renderer>().sharedMaterial = Palette.Silo;
            BuildingOcclusionFade.AttachTo(fallback);
        }

        private void BuildWindmill()
        {
            // One pivot at the tower base lets the whole mill face left while
            // the tower stays planted in the same spot. The door and blades
            // are local children, so a -90 degree yaw turns the front from
            // +Z toward -X without moving the tower itself.
            var body = new GameObject("Mill Body");
            body.transform.SetParent(transform, false);
            body.transform.localPosition = new Vector3(10f, 0f, 3f);
            body.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);

            var tower = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tower.name = "Mill Tower";
            tower.transform.SetParent(body.transform, false);
            tower.transform.localPosition = new Vector3(0f, 4f, 0f);
            tower.transform.localScale = new Vector3(3f, 4f, 3f);
            tower.GetComponent<Renderer>().sharedMaterial = Palette.Silo;

            var cap = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cap.name = "Mill Cap";
            cap.transform.SetParent(body.transform, false);
            cap.transform.localPosition = new Vector3(0f, 8.15f, 0f);
            cap.transform.localScale = new Vector3(3.4f, 0.2f, 3.4f);
            cap.GetComponent<Renderer>().sharedMaterial = Palette.SiloRoof;
            RuntimeUtility.Destroy(cap.GetComponent<Collider>());

            CreateCube(
                body.transform,
                "Mill Door",
                new Vector3(0f, 1.1f, 1.5f),
                new Vector3(1.4f, 2.2f, 0.2f),
                Palette.Wood,
                false);

            var hub = new GameObject("Mill Blades");
            hub.transform.SetParent(body.transform, false);
            hub.transform.localPosition = new Vector3(0f, 7.1f, 1.7f);
            _millBlades = hub.transform;

            for (int i = 0; i < 4; i++)
            {
                var blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
                blade.name = "Mill Blade " + i;
                blade.transform.SetParent(hub.transform, false);
                blade.transform.localRotation = Quaternion.Euler(0f, 0f, i * 45f);
                blade.transform.localPosition = Vector3.zero;
                blade.transform.localScale = new Vector3(0.35f, 5.4f, 0.12f);
                blade.GetComponent<Renderer>().sharedMaterial = Palette.Wood;
                RuntimeUtility.Destroy(blade.GetComponent<Collider>());
            }

            var axle = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            axle.name = "Mill Axle";
            axle.transform.SetParent(hub.transform, false);
            axle.transform.localScale = new Vector3(0.55f, 0.55f, 0.55f);
            axle.GetComponent<Renderer>().sharedMaterial = Palette.Dark;
            RuntimeUtility.Destroy(axle.GetComponent<Collider>());
            BuildingOcclusionFade.AttachTo(body);
        }

        private void CreateCube(
            string name,
            Vector3 localPosition,
            Vector3 localScale,
            Material material,
            bool collider)
        {
            CreateCube(transform, name, localPosition, localScale, material, collider);
        }

        private static void CreateCube(
            Transform parent,
            string name,
            Vector3 localPosition,
            Vector3 localScale,
            Material material,
            bool collider)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = localPosition;
            cube.transform.localScale = localScale;
            cube.GetComponent<Renderer>().sharedMaterial = material;
            if (!collider)
            {
                RuntimeUtility.Destroy(cube.GetComponent<Collider>());
            }
        }

        private void Update()
        {
            if (_millBlades != null)
            {
                _millBlades.Rotate(0f, 0f, 22f * Time.deltaTime, Space.Self);
            }

            if (_player == null)
            {
                return;
            }

            Vector3 delta = _player.position - transform.position;
            delta.y = 0f;
            PlayerInRange = delta.sqrMagnitude <= Radius * Radius;

            bool driving = Game.Context != null
                           && Game.Context.Vehicles != null
                           && Game.Context.Vehicles.IsDriving;

            if (PlayerInRange && !driving && !UIManager.IsModalOpen && Input.GetKeyDown(KeyCode.F))
            {
                SellAll();
            }
        }

        /// <summary>
        /// Sells the player cargo and any trailer cargo that is physically
        /// close to this sales point. Public so the smoke test can run the
        /// economy cycle without simulating the player walking into range.
        /// </summary>
        public int SellAll()
        {
            List<CargoHold> holds = CollectInRangeHolds();
            var amounts = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
            float totalLiters = 0f;

            foreach (CargoHold hold in holds)
            {
                totalLiters += hold.TotalLiters;
                foreach (KeyValuePair<string, float> pair in hold.Contents)
                {
                    if (pair.Value <= 0f)
                    {
                        continue;
                    }

                    amounts.TryGetValue(pair.Key, out float previous);
                    amounts[pair.Key] = previous + pair.Value;
                }
            }

            if (totalLiters <= 0f)
            {
                ShowToast(DisplayName + ": груз пуст. Сначала уберите урожай.");
                Game.Context?.Audio?.PlayError();
                LastSaleValue = 0;
                LastSaleLiters = 0f;
                return 0;
            }

            var prices = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<string, float> pair in amounts)
            {
                prices[pair.Key] = GetPricePerLiter(pair.Key, pair.Value);
            }

            int total = 0;
            float litersSold = 0f;
            var summary = new StringBuilder();

            foreach (CargoHold hold in holds)
            {
                foreach (KeyValuePair<string, float> pair in hold.Contents)
                {
                    if (pair.Value <= 0f)
                    {
                        continue;
                    }

                    CropDefinition crop = _crops != null ? _crops.Get(pair.Key) : null;
                    string name = crop != null ? crop.DisplayName : pair.Key;
                    float price = prices.TryGetValue(pair.Key, out float quoted)
                        ? quoted
                        : GetPricePerLiter(pair.Key, pair.Value);
                    int value = Mathf.RoundToInt(pair.Value * price);

                    total += value;
                    litersSold += pair.Value;

                    _soldToday.TryGetValue(pair.Key, out float alreadySold);
                    _soldToday[pair.Key] = alreadySold + pair.Value;

                    try
                    {
                        Sold?.Invoke(pair.Key, pair.Value, value);
                    }
                    catch (Exception exception)
                    {
                        Debug.LogWarning("Farm3D: sale listener failed: " + exception.Message);
                    }

                    if (summary.Length > 0)
                    {
                        summary.Append(", ");
                    }

                    summary.Append(name);
                    summary.Append(' ');
                    summary.Append(Format.Liters(pair.Value));
                    summary.Append(" · ");
                    summary.Append(Format.Money(value));
                }
            }

            _wallet?.Add(total);
            Game.Context?.Finance?.Income(FinanceCategory.Harvest, total);

            foreach (CargoHold hold in holds)
            {
                hold.Clear();
            }

            LastSaleValue = total;
            LastSaleLiters = litersSold;

            if (total > 0)
            {
                ShowGainOnHud(total);
                Game.Context?.Audio?.PlaySale();
            }

            string message = $"Продано на точке «{DisplayName}»: {summary} · +{Format.Money(total)}";
            ShowToast(message);
            Debug.Log("Farm3D: " + message);

            return total;
        }

        public string GetPrompt()
        {
            float liters = InRangeLiters();
            if (liters <= 0f)
            {
                return DisplayName + " · точка продажи\nГруз пуст — сначала уберите урожай";
            }

            int value = EstimatedValueInRange();
            bool discounted = IsVolumeDiscounted();
            return "F — продать урожай · " + DisplayName + " ×"
                   + Format.Decimal(PriceMultiplier, 2)
                   + "\n" + Format.Liters(liters) + " · ~" + Format.Money(value)
                   + (discounted ? " · объёмная скидка" : string.Empty);
        }

        private bool IsVolumeDiscounted()
        {
            foreach (KeyValuePair<string, float> pair in CollectCropAmounts(CollectInRangeHolds()))
            {
                if (GetVolumeFactor(pair.Key, pair.Value) < 0.985f)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Money the player would get right now for everything this point can
        /// reach (player cargo plus trailers parked close enough).
        /// </summary>
        public int EstimatedValueInRange()
        {
            int value = 0;
            foreach (KeyValuePair<string, float> pair in CollectCropAmounts(CollectInRangeHolds()))
            {
                value += Mathf.RoundToInt(pair.Value * GetPricePerLiter(pair.Key, pair.Value));
            }

            return value;
        }

        private float InRangeLiters()
        {
            float liters = 0f;
            foreach (CargoHold hold in CollectInRangeHolds())
            {
                liters += hold.TotalLiters;
            }

            return liters;
        }

        private List<CargoHold> CollectInRangeHolds()
        {
            var holds = new List<CargoHold>(1 + _externalCargo.Count);
            if (_cargo != null)
            {
                holds.Add(_cargo);
            }

            for (int i = 0; i < _externalCargo.Count; i++)
            {
                CargoHold external = _externalCargo[i];
                if (external != null
                    && external != _cargo
                    && external.TotalLiters > 0f
                    && ExternalCargoInRange(i))
                {
                    holds.Add(external);
                }
            }

            return holds;
        }

        private static Dictionary<string, float> CollectCropAmounts(List<CargoHold> holds)
        {
            var amounts = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
            foreach (CargoHold hold in holds)
            {
                foreach (KeyValuePair<string, float> pair in hold.Contents)
                {
                    if (pair.Value <= 0f)
                    {
                        continue;
                    }

                    amounts.TryGetValue(pair.Key, out float previous);
                    amounts[pair.Key] = previous + pair.Value;
                }
            }

            return amounts;
        }

        private bool ExternalCargoInRange(int index)
        {
            if (index < 0 || index >= _externalCargo.Count || _externalCargo[index] == null)
            {
                return false;
            }

            Transform cargoTransform = index < _externalTransforms.Count
                ? _externalTransforms[index]
                : null;

            if (cargoTransform == null)
            {
                return true;
            }

            Vector3 delta = cargoTransform.position - transform.position;
            delta.y = 0f;
            return delta.sqrMagnitude <= Radius * Radius * 4f;
        }

        public SalesPointSaveData CaptureSales()
        {
            var data = new SalesPointSaveData { Id = Id };
            foreach (KeyValuePair<string, float> pair in _soldToday)
            {
                if (!string.IsNullOrEmpty(pair.Key) && pair.Value > 0f)
                {
                    data.SoldToday.Add(new CargoEntry(pair.Key, pair.Value));
                }
            }

            return data;
        }

        public void RestoreSales(SalesPointSaveData data)
        {
            _soldToday.Clear();
            if (data == null || data.SoldToday == null)
            {
                return;
            }

            foreach (CargoEntry entry in data.SoldToday)
            {
                if (entry == null || string.IsNullOrEmpty(entry.CropId) || entry.Liters <= 0f)
                {
                    continue;
                }

                _soldToday.TryGetValue(entry.CropId, out float previous);
                _soldToday[entry.CropId] = previous + entry.Liters;
            }
        }

        private static void ShowToast(string message)
        {
            if (Game.Context != null && Game.Context.UI != null && Game.Context.UI.Hud != null)
            {
                Game.Context.UI.Hud.ShowToast(message);
            }
        }

        private static void ShowGainOnHud(int total)
        {
            if (Game.Context?.UI?.Hud != null)
            {
                Game.Context.UI.Hud.ShowMoneyGain(total);
            }
        }
    }
}
