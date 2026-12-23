using System.Collections.Generic;
using Farm3D.Core;
using Farm3D.UI;
using UnityEngine;
using UnityEngine.Rendering;

namespace Farm3D.Economy
{
    /// <summary>
    /// Interaction zone around the farm silo. The silo itself is built by
    /// FarmsteadBuilder; this component owns the warehouse prompt, the visual
    /// intake and the bridge between the UI and nearby cargo holds.
    /// </summary>
    public sealed class StoragePoint : MonoBehaviour
    {
        private const float MaxTrailerDistance = 24f;

        private GrainStorage _storage;
        private CargoHold _playerCargo;
        private Transform _player;

        public float Radius { get; private set; } = 8f;
        public bool PlayerInRange { get; private set; }
        public GrainStorage Storage => _storage;

        public static StoragePoint Create(
            Transform parent,
            GrainStorage storage,
            CargoHold playerCargo,
            Transform player,
            Vector3 position,
            float radius)
        {
            var go = new GameObject("Farm Storage");
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            var point = go.AddComponent<StoragePoint>();
            point._storage = storage;
            point._playerCargo = playerCargo;
            point._player = player;
            point.Radius = Mathf.Clamp(radius, 4f, 16f);
            point.BuildVisuals();
            return point;
        }

        private void BuildVisuals()
        {
            GameObject apron = LowPolyProps.SpawnModel(
                transform,
                "Storage Apron",
                LowPolyProps.GetCylinder("Storage Apron", 11f, 0.024f, 16),
                Palette.Concrete,
                false,
                false);
            apron.transform.localPosition = new Vector3(0f, 0.035f, 0f);

            GameObject heap = LowPolyProps.SpawnModel(
                transform,
                "Grain Heap",
                LowPolyProps.GetSphere("Grain Heap", 1f),
                Palette.Straw,
                false);
            heap.transform.localPosition = new Vector3(2.6f, 0.28f, 1.6f);
            heap.transform.localScale = new Vector3(2.3f, 0.5f, 2.3f);

            GameObject intake = LowPolyProps.SpawnModel(
                transform,
                "Intake Hopper",
                LowPolyProps.GetBox("Intake Hopper", new Vector3(1.4f, 1.2f, 1.4f), 0.05f),
                Palette.Concrete,
                true);
            intake.transform.localPosition = new Vector3(1.2f, 0.7f, 2.4f);

            GameObject post = LowPolyProps.SpawnModel(
                transform,
                "Storage Sign Post",
                LowPolyProps.GetBox("Storage Sign Post", new Vector3(0.22f, 2.4f, 0.22f), 0.02f),
                Palette.Dark,
                false);
            post.transform.localPosition = new Vector3(-4.2f, 1.2f, 3.6f);

            GameObject board = LowPolyProps.SpawnModel(
                transform,
                "Storage Sign Board",
                LowPolyProps.GetBox("Storage Sign Board", new Vector3(3.4f, 1.3f, 0.16f), 0.025f),
                Palette.Concrete,
                false);
            board.transform.localPosition = new Vector3(-4.2f, 2.7f, 3.6f);

            // The sign sits between the camera and the silo from the west.
            // Keep the marker text and the ground pad visible.
            gameObject.AddComponent<BuildingOcclusionFade>().Configure(
                new[] { board.GetComponent<Renderer>(), post.GetComponent<Renderer>() },
                BuildingOcclusionFade.DefaultHiddenAlpha);

            WorldLabel.Create(
                transform,
                "СКЛАД",
                new Vector3(-4.2f, 4.4f, 3.6f),
                new Color(0.92f, 0.90f, 0.78f),
                4.5f);
        }

        private void Update()
        {
            if (_player != null)
            {
                Vector3 delta = _player.position - transform.position;
                delta.y = 0f;
                PlayerInRange = delta.sqrMagnitude <= Radius * Radius;
            }

            bool driving = Game.Context != null
                           && Game.Context.Vehicles != null
                           && Game.Context.Vehicles.IsDriving;

            if (PlayerInRange
                && !driving
                && !UIManager.IsModalOpen
                && Input.GetKeyDown(KeyCode.F))
            {
                Game.Context?.UI?.Panels?.OpenWarehouse();
            }
        }

        public bool IsInRange(Vector3 worldPosition)
        {
            Vector3 delta = worldPosition - transform.position;
            delta.y = 0f;
            return delta.sqrMagnitude <= Radius * Radius;
        }

        /// <summary>
        /// The hold used by per-crop deposit/withdraw buttons: the nearest
        /// trailer parked by the silo, otherwise the player's hand cargo.
        /// </summary>
        public CargoHold GetTransferCargo(out string label)
        {
            CargoHold best = null;
            float bestDistance = MaxTrailerDistance;

            GameContext context = Game.Context;
            if (context != null && context.Vehicles != null)
            {
                IReadOnlyList<Vehicles.TrailerController> trailers = context.Vehicles.Trailers;
                for (int i = 0; i < trailers.Count; i++)
                {
                    Vehicles.TrailerController trailer = trailers[i];
                    if (trailer == null || trailer.Cargo == null)
                    {
                        continue;
                    }

                    float distance = trailer.DistanceTo(transform.position);
                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        best = trailer.Cargo;
                    }
                }
            }

            if (best != null)
            {
                label = "прицеп · " + Format.Number(Mathf.RoundToInt(bestDistance)) + " м";
                return best;
            }

            label = _playerCargo != null ? "ручной груз" : "нет груза";
            return _playerCargo;
        }

        /// <summary>
        /// Bulk deposit from every trailer parked at the silo plus the player
        /// cargo, so a hand load is not lost when an empty trailer stands by.
        /// </summary>
        public float DepositAllNearby(GrainStorage storage)
        {
            if (storage == null)
            {
                return 0f;
            }

            float moved = 0f;
            GameContext context = Game.Context;
            if (context != null && context.Vehicles != null)
            {
                IReadOnlyList<Vehicles.TrailerController> trailers = context.Vehicles.Trailers;
                for (int i = 0; i < trailers.Count; i++)
                {
                    Vehicles.TrailerController trailer = trailers[i];
                    if (trailer != null
                        && trailer.Cargo != null
                        && trailer.DistanceTo(transform.position) <= MaxTrailerDistance)
                    {
                        moved += storage.DepositFrom(trailer.Cargo);
                    }
                }
            }

            if (_playerCargo != null)
            {
                moved += storage.DepositFrom(_playerCargo);
            }

            return moved;
        }

        public float NearbyTrailerLiters()
        {
            float liters = 0f;
            GameContext context = Game.Context;
            if (context != null && context.Vehicles != null)
            {
                IReadOnlyList<Vehicles.TrailerController> trailers = context.Vehicles.Trailers;
                for (int i = 0; i < trailers.Count; i++)
                {
                    Vehicles.TrailerController trailer = trailers[i];
                    if (trailer != null
                        && trailer.Cargo != null
                        && trailer.DistanceTo(transform.position) <= MaxTrailerDistance)
                    {
                        liters += trailer.Cargo.TotalLiters;
                    }
                }
            }

            if (_playerCargo != null)
            {
                liters += _playerCargo.TotalLiters;
            }

            return liters;
        }

        public string GetPrompt()
        {
            float capacity = _storage != null ? _storage.CapacityL : 0f;
            float used = _storage != null ? _storage.TotalLiters : 0f;
            return "СКЛАД · СИЛОС\nF — открыть · "
                   + Format.Liters(used) + " / " + Format.Liters(capacity);
        }

        public string GetDrivingPrompt()
        {
            float capacity = _storage != null ? _storage.CapacityL : 0f;
            float used = _storage != null ? _storage.TotalLiters : 0f;
            return "Склад: остановитесь и выйдите (F)\n"
                   + Format.Liters(used) + " / " + Format.Liters(capacity);
        }
    }
}
