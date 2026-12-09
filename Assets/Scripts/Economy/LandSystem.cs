using System;
using System.Collections.Generic;
using Farm3D.Core;
using Farm3D.Fields;
using Farm3D.UI;
using UnityEngine;
using UnityEngine.Rendering;

namespace Farm3D.Economy
{
    /// <summary>One field that can be bought or is already owned.</summary>
    public sealed class LandPlot
    {
        public FieldGrid Field;
        public int Price;

        public string Id => Field != null ? Field.Id : string.Empty;
        public string DisplayName => Field != null ? Field.DisplayName : "Участок";
        public bool IsOwned => Field != null && Field.IsOwned;
    }

    /// <summary>
    /// Land ownership for the four farm fields. The two starter fields belong
    /// to the farm from the beginning; the smaller plots are sold for a price
    /// based on their area. Buying a plot unlocks all field work on it.
    /// </summary>
    public sealed class LandSystem
    {
        private static readonly string[] StarterFieldIds = { "A", "B" };

        private readonly FieldManager _fields;
        private readonly Wallet _wallet;
        private readonly FinanceSystem _finance;
        private readonly HUD _hud;
        private readonly Transform _worldRoot;
        private readonly int _pricePerHectare;
        private readonly List<LandPlot> _plots = new List<LandPlot>(4);
        private readonly Dictionary<string, GameObject> _saleSigns =
            new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);

        public IReadOnlyList<LandPlot> Plots => _plots;
        public int OwnedLandValue { get; private set; }

        public event Action OnChanged;

        public LandSystem(
            Transform worldRoot,
            FieldManager fields,
            Wallet wallet,
            FinanceSystem finance,
            HUD hud,
            int pricePerHectare)
        {
            _worldRoot = worldRoot;
            _fields = fields;
            _wallet = wallet;
            _finance = finance;
            _hud = hud;
            _pricePerHectare = Mathf.Max(1, pricePerHectare);

            BuildPlots();
            ApplyOwnership(StarterFieldIds, true);
        }

        public bool IsOwned(string fieldId)
        {
            FieldGrid field = _fields != null ? _fields.GetById(fieldId) : null;
            return field != null && field.IsOwned;
        }

        public int GetPrice(FieldGrid field)
        {
            if (field == null)
            {
                return 0;
            }

            float hectares = field.Width * field.Depth / 10000f;
            int raw = Mathf.RoundToInt(hectares * _pricePerHectare);
            return Mathf.Max(1000, Mathf.RoundToInt(raw / 1000f) * 1000);
        }

        public LandPlot GetPlot(string fieldId)
        {
            if (string.IsNullOrEmpty(fieldId))
            {
                return null;
            }

            for (int i = 0; i < _plots.Count; i++)
            {
                if (string.Equals(_plots[i].Id, fieldId, StringComparison.OrdinalIgnoreCase))
                {
                    return _plots[i];
                }
            }

            return null;
        }

        public bool CanAfford(LandPlot plot)
        {
            return plot != null && (_wallet == null || _wallet.CanAfford(plot.Price));
        }

        public bool TryBuy(string fieldId)
        {
            LandPlot plot = GetPlot(fieldId);
            if (plot == null || plot.Field == null)
            {
                _hud?.ShowToast("Этот участок не продаётся.");
                return false;
            }

            if (plot.IsOwned)
            {
                _hud?.ShowToast(plot.DisplayName + " уже в собственности.");
                return false;
            }

            if (_wallet != null && !_wallet.CanAfford(plot.Price))
            {
                _hud?.ShowToast(
                    "Недостаточно денег на землю: нужно " + Format.Money(plot.Price) + ".");
                return false;
            }

            _wallet?.Spend(plot.Price);
            _finance?.Expense(FinanceCategory.Land, plot.Price);
            plot.Field.SetOwned(true);
            RemoveSaleSign(plot.Id);
            RefreshPlots();
            _fields?.RefreshVisuals();

            _hud?.ShowToast(
                "Куплена земля: "
                + plot.DisplayName
                + " · -"
                + Format.Money(plot.Price));
            Game.Context?.SaveManager?.RequestAutoSave();
            OnChanged?.Invoke();
            return true;
        }

        public List<string> CaptureOwnedIds()
        {
            var owned = new List<string>(4);
            if (_fields == null || _fields.Fields == null)
            {
                return owned;
            }

            for (int i = 0; i < _fields.Fields.Count; i++)
            {
                FieldGrid field = _fields.Fields[i];
                if (field != null && field.IsOwned)
                {
                    owned.Add(field.Id);
                }
            }

            return owned;
        }

        /// <summary>
        /// Applies ownership from a save. Version 1 saves predate land trading,
        /// so they keep every field they used to work.
        /// </summary>
        public void Restore(List<string> ownedIds, bool legacyAllOwned)
        {
            var owned = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (legacyAllOwned)
            {
                if (_fields != null && _fields.Fields != null)
                {
                    for (int i = 0; i < _fields.Fields.Count; i++)
                    {
                        FieldGrid field = _fields.Fields[i];
                        if (field != null)
                        {
                            owned.Add(field.Id);
                        }
                    }
                }
            }
            else if (ownedIds != null && ownedIds.Count > 0)
            {
                for (int i = 0; i < ownedIds.Count; i++)
                {
                    if (!string.IsNullOrEmpty(ownedIds[i]))
                    {
                        owned.Add(ownedIds[i]);
                    }
                }
            }
            else
            {
                for (int i = 0; i < StarterFieldIds.Length; i++)
                {
                    owned.Add(StarterFieldIds[i]);
                }
            }

            ApplyOwnership(owned, true);
        }

        private void BuildPlots()
        {
            _plots.Clear();
            if (_fields == null || _fields.Fields == null)
            {
                return;
            }

            for (int i = 0; i < _fields.Fields.Count; i++)
            {
                FieldGrid field = _fields.Fields[i];
                if (field == null || IsStarter(field.Id))
                {
                    continue;
                }

                _plots.Add(new LandPlot
                {
                    Field = field,
                    Price = GetPrice(field)
                });
            }
        }

        private void ApplyOwnership(IEnumerable<string> ownedIds, bool createSigns)
        {
            var owned = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (ownedIds != null)
            {
                foreach (string id in ownedIds)
                {
                    if (!string.IsNullOrEmpty(id))
                    {
                        owned.Add(id);
                    }
                }
            }

            if (_fields != null && _fields.Fields != null)
            {
                for (int i = 0; i < _fields.Fields.Count; i++)
                {
                    FieldGrid field = _fields.Fields[i];
                    if (field == null)
                    {
                        continue;
                    }

                    bool isOwned = owned.Contains(field.Id);
                    field.SetOwned(isOwned);

                    if (isOwned)
                    {
                        RemoveSaleSign(field.Id);
                    }
                    else if (createSigns)
                    {
                        LandPlot plot = GetPlot(field.Id);
                        if (plot != null)
                        {
                            CreateSaleSign(plot);
                        }
                    }
                }
            }

            RefreshPlots();
            _fields?.RefreshVisuals();
            OnChanged?.Invoke();
        }

        private void RefreshPlots()
        {
            int value = 0;
            if (_fields != null && _fields.Fields != null)
            {
                for (int i = 0; i < _fields.Fields.Count; i++)
                {
                    FieldGrid field = _fields.Fields[i];
                    if (field != null && field.IsOwned)
                    {
                        value += GetPrice(field);
                    }
                }
            }

            OwnedLandValue = value;
        }

        private void CreateSaleSign(LandPlot plot)
        {
            if (plot == null || plot.Field == null || _saleSigns.ContainsKey(plot.Id))
            {
                return;
            }

            var sign = new GameObject("Land For Sale " + plot.Id);
            sign.transform.SetParent(_worldRoot, false);

            FieldGrid field = plot.Field;
            Vector3 center = field.Center;
            sign.transform.position = new Vector3(
                center.x,
                0f,
                center.z - field.Depth * 0.5f - 2f);

            GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cube);
            post.name = "Post";
            post.transform.SetParent(sign.transform, false);
            post.transform.localPosition = new Vector3(0f, 1.15f, 0f);
            post.transform.localScale = new Vector3(0.22f, 2.3f, 0.22f);
            post.GetComponent<Renderer>().sharedMaterial = Palette.Wood;
            RuntimeUtility.Destroy(post.GetComponent<Collider>());

            GameObject board = GameObject.CreatePrimitive(PrimitiveType.Cube);
            board.name = "Board";
            board.transform.SetParent(sign.transform, false);
            board.transform.localPosition = new Vector3(0f, 2.55f, 0f);
            board.transform.localScale = new Vector3(5.2f, 1.5f, 0.18f);
            var boardRenderer = board.GetComponent<Renderer>();
            boardRenderer.sharedMaterial = Palette.SellPad;
            boardRenderer.shadowCastingMode = ShadowCastingMode.Off;
            RuntimeUtility.Destroy(board.GetComponent<Collider>());

            WorldLabel.Create(
                sign.transform,
                "ПРОДАЁТСЯ · " + Format.Money(plot.Price),
                new Vector3(0f, 4.15f, 0f),
                new Color(0.96f, 0.80f, 0.28f),
                5f);

            _saleSigns[plot.Id] = sign;
        }

        private void RemoveSaleSign(string fieldId)
        {
            if (string.IsNullOrEmpty(fieldId)
                || !_saleSigns.TryGetValue(fieldId, out GameObject sign))
            {
                return;
            }

            _saleSigns.Remove(fieldId);
            RuntimeUtility.Destroy(sign);
        }

        private static bool IsStarter(string fieldId)
        {
            for (int i = 0; i < StarterFieldIds.Length; i++)
            {
                if (string.Equals(StarterFieldIds[i], fieldId, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
