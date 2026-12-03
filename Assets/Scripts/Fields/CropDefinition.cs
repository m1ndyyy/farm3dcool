using System;
using System.Collections.Generic;
using UnityEngine;

namespace Farm3D.Fields
{
    /// <summary>
    /// One crop from Data/crops.json. Numbers come from fs25index and
    /// Field Profit Lab; see MECHANICS.md for sources.
    /// </summary>
    [Serializable]
    public sealed class CropDefinition
    {
        public string Id;
        public string DisplayName;
        public float YieldLPerHa;
        public float SeedLPerHa;
        public float PricePer1000L;
        public float GrowthHours;
        public string[] StageColors;
        public int[] SowMonths;
        public int[] HarvestMonths;

        [NonSerialized] private Color[] _stageColors;

        public float PricePerLiter => PricePer1000L / 1000f;

        public float YieldPerCell(float cellSizeMeters)
        {
            return YieldLPerHa * (cellSizeMeters * cellSizeMeters) / 10000f;
        }

        public float SeedPerCell(float cellSizeMeters)
        {
            return SeedLPerHa * (cellSizeMeters * cellSizeMeters) / 10000f;
        }

        public Color GetStageColor(int stage)
        {
            if (_stageColors == null)
            {
                _stageColors = new Color[5];
                for (int i = 0; i < _stageColors.Length; i++)
                {
                    if (StageColors != null
                        && i < StageColors.Length
                        && ColorUtility.TryParseHtmlString(StageColors[i], out Color parsed))
                    {
                        _stageColors[i] = parsed;
                    }
                    else
                    {
                        _stageColors[i] = Color.Lerp(
                            new Color(0.24f, 0.44f, 0.15f),
                            new Color(0.86f, 0.72f, 0.24f),
                            i / 4f);
                    }
                }
            }

            return _stageColors[Mathf.Clamp(stage, 0, 4)];
        }
    }

    /// <summary>
    /// Loads and indexes the crop catalog.
    /// </summary>
    [Serializable]
    public sealed class CropDatabase
    {
        public CropDefinition[] Crops;

        [NonSerialized] private Dictionary<string, CropDefinition> _byId;

        public int Count => Crops != null ? Crops.Length : 0;

        public static CropDatabase Load()
        {
            TextAsset asset = Resources.Load<TextAsset>("Data/crops");
            if (asset == null)
            {
                Debug.LogError("Farm3D: Data/crops.json is missing.");
                return new CropDatabase { Crops = new CropDefinition[0] };
            }

            CropDatabase database = JsonUtility.FromJson<CropDatabase>(asset.text);
            if (database == null || database.Crops == null)
            {
                Debug.LogError("Farm3D: failed to parse Data/crops.json.");
                return new CropDatabase { Crops = new CropDefinition[0] };
            }

            return database;
        }

        public CropDefinition Get(string cropId)
        {
            if (string.IsNullOrEmpty(cropId))
            {
                return null;
            }

            if (_byId == null)
            {
                _byId = new Dictionary<string, CropDefinition>(StringComparer.OrdinalIgnoreCase);
                if (Crops != null)
                {
                    foreach (CropDefinition crop in Crops)
                    {
                        if (crop != null && !string.IsNullOrEmpty(crop.Id))
                        {
                            _byId[crop.Id] = crop;
                        }
                    }
                }
            }

            return _byId.TryGetValue(cropId, out CropDefinition result) ? result : null;
        }
    }
}
