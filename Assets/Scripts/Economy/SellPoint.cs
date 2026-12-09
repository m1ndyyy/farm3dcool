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
    /// Sell point near the farmyard. The player walks into range and presses F
    /// to sell everything currently in the cargo hold.
    /// </summary>
    public sealed class SellPoint : MonoBehaviour
    {
        private Wallet _wallet;
        private CargoHold _cargo;
        private MarketSystem _market;
        private CropDatabase _crops;
        private Transform _player;

        public float Radius { get; private set; }
        public float PriceMultiplier { get; private set; }
        public bool PlayerInRange { get; private set; }
        public int LastSaleValue { get; private set; }
        public float LastSaleLiters { get; private set; }

        /// <summary>
        /// Raised once per crop lot after a successful sale. The online bridge
        /// listens to this event; exceptions in subscribers never break the
        /// economy transaction itself.
        /// </summary>
        public event Action<string, float, int> Sold;

        private readonly List<CargoHold> _externalCargo = new List<CargoHold>(2);
        private readonly List<Transform> _externalTransforms = new List<Transform>(2);

        /// <summary>
        /// First registered external hold (normally the starter trailer).
        /// Kept for compatibility; VehicleManager registers every trailer.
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

        public static SellPoint Create(
            Transform parent,
            GameConfig config,
            Wallet wallet,
            CargoHold cargo,
            MarketSystem market,
            CropDatabase crops,
            Transform player)
        {
            var go = new GameObject("Sell Point");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(config.SellPointX, 0f, config.SellPointZ);

            var sellPoint = go.AddComponent<SellPoint>();
            sellPoint.Initialize(config, wallet, cargo, market, crops, player);
            return sellPoint;
        }

        private void Initialize(
            GameConfig config,
            Wallet wallet,
            CargoHold cargo,
            MarketSystem market,
            CropDatabase crops,
            Transform player)
        {
            _wallet = wallet;
            _cargo = cargo;
            _market = market;
            _crops = crops;
            _player = player;
            Radius = config.SellPointRadius;
            PriceMultiplier = config.MarketMultiplier;

            BuildVisuals();
        }

        private void BuildVisuals()
        {
            var pad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pad.name = "Sale Pad";
            pad.transform.SetParent(transform, false);
            pad.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            pad.transform.localScale = new Vector3(14f, 0.015f, 14f);
            var padRenderer = pad.GetComponent<Renderer>();
            padRenderer.sharedMaterial = Palette.SellPad;
            padRenderer.shadowCastingMode = ShadowCastingMode.Off;
            RuntimeUtility.Destroy(pad.GetComponent<Collider>());

            GameObject silo = ModelLibrary.Spawn(
                "Models/Silo",
                transform,
                transform.position + new Vector3(10f, 0f, 4f),
                0f,
                0f,
                true);
            if (silo == null)
            {
                var fallback = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                fallback.name = "Silo";
                fallback.transform.SetParent(transform, false);
                fallback.transform.localPosition = new Vector3(10f, 6f, 4f);
                fallback.transform.localScale = new Vector3(4f, 6f, 4f);
                fallback.GetComponent<Renderer>().sharedMaterial = Palette.Silo;
            }
            else
            {
                silo.name = "Silo";
            }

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
            board.transform.localScale = new Vector3(4f, 1.4f, 0.18f);
            board.GetComponent<Renderer>().sharedMaterial = Palette.SellPad;

            WorldLabel.Create(
                transform,
                "ПРОДАЖА",
                new Vector3(-5f, 4.6f, 5f),
                new Color(0.95f, 0.78f, 0.24f),
                5f);
        }

        private void Update()
        {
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
        /// close to the sell point. Public so the smoke test can run the
        /// economy cycle without simulating the player walking into range.
        /// </summary>
        public int SellAll()
        {
            var holds = new List<CargoHold>(1 + _externalCargo.Count);
            if (_cargo != null)
            {
                holds.Add(_cargo);
            }

            for (int i = 0; i < _externalCargo.Count; i++)
            {
                CargoHold external = _externalCargo[i];
                if (external != null && external != _cargo && ExternalCargoInRange(i))
                {
                    holds.Add(external);
                }
            }

            float totalLiters = 0f;
            foreach (CargoHold hold in holds)
            {
                totalLiters += hold.TotalLiters;
            }

            if (totalLiters <= 0f)
            {
                ShowToast("Груз пуст. Сначала уберите урожай.");
                LastSaleValue = 0;
                LastSaleLiters = 0f;
                return 0;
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
                    float price = _market != null
                        ? _market.GetSellPricePerLiter(pair.Key, PriceMultiplier)
                        : 0f;
                    int value = Mathf.RoundToInt(pair.Value * price);

                    total += value;
                    litersSold += pair.Value;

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
            }

            string message = $"Продано: {summary} · +{Format.Money(total)}";
            ShowToast(message);
            Debug.Log("Farm3D: " + message);

            return total;
        }

        public string GetPrompt()
        {
            float liters = _cargo != null ? _cargo.TotalLiters : 0f;
            for (int i = 0; i < _externalCargo.Count; i++)
            {
                CargoHold external = _externalCargo[i];
                if (external != null && external != _cargo && ExternalCargoInRange(i))
                {
                    liters += external.TotalLiters;
                }
            }

            if (liters <= 0f)
            {
                return "Точка продажи · груз пуст\nСначала уберите урожай";
            }

            return $"F — продать урожай\n{Format.Liters(liters)} · ~{Format.Money(EstimatedValueInRange())}";
        }

        /// <summary>
        /// Money the player would get right now for everything the sell point
        /// can reach (player cargo plus trailers parked close enough).
        /// </summary>
        public int EstimatedValueInRange()
        {
            int value = 0;
            AddEstimatedValue(_cargo, ref value);

            for (int i = 0; i < _externalCargo.Count; i++)
            {
                CargoHold external = _externalCargo[i];
                if (external != null && external != _cargo && ExternalCargoInRange(i))
                {
                    AddEstimatedValue(external, ref value);
                }
            }

            return value;
        }

        private void AddEstimatedValue(CargoHold hold, ref int value)
        {
            if (hold == null)
            {
                return;
            }

            foreach (KeyValuePair<string, float> pair in hold.Contents)
            {
                if (pair.Value <= 0f)
                {
                    continue;
                }

                float price = _market != null
                    ? _market.GetSellPricePerLiter(pair.Key, PriceMultiplier)
                    : 0f;
                value += Mathf.RoundToInt(pair.Value * price);
            }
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
