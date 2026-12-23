using System;
using System.Collections.Generic;
using UnityEngine;

namespace Farm3D.Fields
{
    /// <summary>
    /// Layout of one field in world space.
    /// </summary>
    [Serializable]
    public struct FieldDefinition
    {
        public string Id;
        public string DisplayName;
        public float CenterX;
        public float CenterZ;
        public int CellsX;
        public int CellsZ;

        public FieldDefinition(string id, string displayName, float centerX, float centerZ, int cellsX, int cellsZ)
        {
            Id = id;
            DisplayName = displayName;
            CenterX = centerX;
            CenterZ = centerZ;
            CellsX = cellsX;
            CellsZ = cellsZ;
        }
    }

    /// <summary>
    /// Data model of one field: a grid of 4x4 m cells with soil, crop and
    /// growth state. Rendering is handled by FieldView.
    /// </summary>
    public sealed class FieldGrid
    {
        public const int GrowthStages = 5;

        private readonly FieldCell[] _cells;
        private readonly CropDatabase _crops;

        public string Id { get; }
        public string DisplayName { get; }
        public int CellsX { get; }
        public int CellsZ { get; }
        public float CellSize { get; }
        public Vector3 Origin { get; }
        public float Width => CellsX * CellSize;
        public float Depth => CellsZ * CellSize;
        public Vector3 Center => Origin + new Vector3(Width * 0.5f, 0f, Depth * 0.5f);

        /// <summary>
        /// False for plots that are still for sale. Field work is blocked on
        /// unowned land; LandSystem flips this flag after a purchase.
        /// </summary>
        public bool IsOwned { get; private set; } = true;

        public event Action Changed;
        public event Action<Vector3, string> Harvested;

        public FieldGrid(FieldDefinition definition, CropDatabase crops, float cellSize)
        {
            Id = definition.Id;
            DisplayName = definition.DisplayName;
            CellsX = Mathf.Max(1, definition.CellsX);
            CellsZ = Mathf.Max(1, definition.CellsZ);
            CellSize = Mathf.Max(1f, cellSize);
            _crops = crops;

            Origin = new Vector3(
                definition.CenterX - Width * 0.5f,
                0f,
                definition.CenterZ - Depth * 0.5f);

            _cells = new FieldCell[CellsX * CellsZ];
            for (int i = 0; i < _cells.Length; i++)
            {
                _cells[i] = FieldCell.CreateStubble();
            }
        }

        public FieldCell GetCell(int x, int z)
        {
            return IsInside(x, z) ? _cells[z * CellsX + x] : FieldCell.CreateStubble();
        }

        /// <summary>
        /// Changes ownership. Selling/creating a plot resets it to stubble so
        /// an unowned field can never hold a harvest the player did not earn.
        /// </summary>
        public void SetOwned(bool owned)
        {
            if (IsOwned == owned)
            {
                return;
            }

            IsOwned = owned;
            if (!owned)
            {
                ResetCells();
            }

            Changed?.Invoke();
        }

        private void ResetCells()
        {
            for (int i = 0; i < _cells.Length; i++)
            {
                _cells[i] = FieldCell.CreateStubble();
            }
        }

        public bool IsInside(int x, int z)
        {
            return x >= 0 && x < CellsX && z >= 0 && z < CellsZ;
        }

        public bool WorldToCell(Vector3 worldPosition, out int x, out int z)
        {
            float localX = worldPosition.x - Origin.x;
            float localZ = worldPosition.z - Origin.z;

            if (localX < 0f || localZ < 0f || localX >= Width || localZ >= Depth)
            {
                x = -1;
                z = -1;
                return false;
            }

            x = Mathf.Clamp(Mathf.FloorToInt(localX / CellSize), 0, CellsX - 1);
            z = Mathf.Clamp(Mathf.FloorToInt(localZ / CellSize), 0, CellsZ - 1);
            return true;
        }

        public Vector3 CellCenter(int x, int z)
        {
            return Origin + new Vector3(
                (x + 0.5f) * CellSize,
                0f,
                (z + 0.5f) * CellSize);
        }

        public bool IsValid(FieldOperation operation, int x, int z)
        {
            return IsInside(x, z) && IsValid(operation, _cells[z * CellsX + x]);
        }

        public bool IsValid(FieldOperation operation, FieldCell cell)
        {
            switch (operation)
            {
                case FieldOperation.Plow:
                    return cell.Soil != SoilState.Sown;
                case FieldOperation.Sow:
                    return cell.Soil == SoilState.Plowed;
                case FieldOperation.Fertilize:
                    return cell.Soil == SoilState.Sown && cell.FertStage < 2;
                case FieldOperation.Harvest:
                    return cell.Soil == SoilState.Sown && cell.GrowthStage >= 4;
                default:
                    return false;
            }
        }

        /// <summary>
        /// True when at least one cell in the brush can accept the operation.
        /// Already touched cells can be excluded to avoid repeated fertilization
        /// during one mouse stroke.
        /// </summary>
        public bool HasValidInBrush(
            FieldOperation operation,
            int centerX,
            int centerZ,
            int radius,
            HashSet<int> exclude = null)
        {
            int minX = Mathf.Max(0, centerX - radius);
            int maxX = Mathf.Min(CellsX - 1, centerX + radius);
            int minZ = Mathf.Max(0, centerZ - radius);
            int maxZ = Mathf.Min(CellsZ - 1, centerZ + radius);

            for (int z = minZ; z <= maxZ; z++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    int index = z * CellsX + x;

                    if (exclude != null && exclude.Contains(index))
                    {
                        continue;
                    }

                    if (IsValid(operation, _cells[index]))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Applies a tool to a square brush. Returns the number of changed cells
        /// and, for harvest, a map of crop id to collected liters.
        /// Excluded cells are skipped and changed cell indices can be collected
        /// by the caller for stroke tracking.
        /// </summary>
        public int Apply(
            FieldOperation operation,
            int centerX,
            int centerZ,
            int radius,
            string cropId,
            out Dictionary<string, float> harvested,
            HashSet<int> exclude = null,
            List<int> changedIndices = null)
        {
            harvested = null;

            if (operation == FieldOperation.Sow && _crops.Get(cropId) == null)
            {
                return 0;
            }

            int minX = Mathf.Max(0, centerX - radius);
            int maxX = Mathf.Min(CellsX - 1, centerX + radius);
            int minZ = Mathf.Max(0, centerZ - radius);
            int maxZ = Mathf.Min(CellsZ - 1, centerZ + radius);
            int applied = 0;

            for (int z = minZ; z <= maxZ; z++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    int index = z * CellsX + x;

                    if (exclude != null && exclude.Contains(index))
                    {
                        continue;
                    }

                    FieldCell cell = _cells[index];

                    if (!IsValid(operation, cell))
                    {
                        continue;
                    }

                    switch (operation)
                    {
                        case FieldOperation.Plow:
                            cell.Soil = SoilState.Plowed;
                            cell.CropId = null;
                            cell.GrowthHours = 0f;
                            cell.GrowthStage = 0;
                            cell.FertStage = 0;
                            cell.Weeds = 0f;
                            break;

                        case FieldOperation.Sow:
                            cell.Soil = SoilState.Sown;
                            cell.CropId = cropId;
                            cell.GrowthHours = 0f;
                            cell.GrowthStage = 0;
                            cell.FertStage = 0;
                            cell.Weeds = 0f;
                            cell.LastCropId = cropId;
                            break;

                        case FieldOperation.Fertilize:
                            cell.FertStage = (byte)Mathf.Min(2, cell.FertStage + 1);
                            break;

                        case FieldOperation.Harvest:
                            CropDefinition crop = _crops.Get(cell.CropId);
                            float liters = crop != null ? GetYield(cell, crop) : 0f;

                            if (liters > 0f)
                            {
                                harvested ??= new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
                                harvested.TryGetValue(cell.CropId, out float previous);
                                harvested[cell.CropId] = previous + liters;
                            }

                            Harvested?.Invoke(CellCenter(x, z), cell.CropId);
                            cell.LastCropId = cell.CropId;
                            cell.Soil = SoilState.Stubble;
                            cell.CropId = null;
                            cell.GrowthHours = 0f;
                            cell.GrowthStage = 0;
                            cell.FertStage = 0;
                            cell.Weeds = 0f;
                            cell.LimeHarvests = (byte)Mathf.Min(3, cell.LimeHarvests + 1);
                            break;
                    }

                    _cells[index] = cell;
                    applied++;
                    changedIndices?.Add(index);
                }
            }

            if (applied > 0)
            {
                Changed?.Invoke();
            }

            return applied;
        }

        /// <summary>
        /// Applies a tool to an oriented rectangle, used by tractor implements.
        /// The rectangle is defined by its center, forward axis, working width
        /// and working length. Any cell that intersects the rectangle is
        /// processed, so a 3 m plow covers one or two 4 m rows depending on
        /// alignment instead of always using a square brush.
        /// </summary>
        public int ApplyFootprint(
            FieldOperation operation,
            Vector3 center,
            Vector3 forward,
            float width,
            float length,
            string cropId,
            out Dictionary<string, float> harvested,
            HashSet<int> exclude = null,
            List<int> changedIndices = null)
        {
            harvested = null;

            if (operation == FieldOperation.Sow && _crops.Get(cropId) == null)
            {
                return 0;
            }

            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f)
            {
                forward = Vector3.forward;
            }

            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            float halfWidth = Mathf.Max(0.1f, width) * 0.5f;
            float halfLength = Mathf.Max(0.1f, length) * 0.5f;
            float cellHalf = CellSize * 0.5f;

            int minX = Mathf.Clamp(
                Mathf.FloorToInt((center.x - halfWidth - halfLength - CellSize - Origin.x) / CellSize),
                0, CellsX - 1);
            int maxX = Mathf.Clamp(
                Mathf.CeilToInt((center.x + halfWidth + halfLength + CellSize - Origin.x) / CellSize),
                0, CellsX - 1);
            int minZ = Mathf.Clamp(
                Mathf.FloorToInt((center.z - halfWidth - halfLength - CellSize - Origin.z) / CellSize),
                0, CellsZ - 1);
            int maxZ = Mathf.Clamp(
                Mathf.CeilToInt((center.z + halfWidth + halfLength + CellSize - Origin.z) / CellSize),
                0, CellsZ - 1);

            int applied = 0;

            for (int z = minZ; z <= maxZ; z++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    int index = z * CellsX + x;

                    if (exclude != null && exclude.Contains(index))
                    {
                        continue;
                    }

                    Vector3 delta = CellCenter(x, z) - center;
                    delta.y = 0f;
                    float lateral = Vector3.Dot(delta, right);
                    float longitudinal = Vector3.Dot(delta, forward);

                    // Harvest a row only when its centre lies under the cutter.
                    // Use a half-open interval to avoid double rows on exact boundaries.
                    bool outside = operation == FieldOperation.Harvest
                        ? lateral < -halfWidth || lateral >= halfWidth
                          || longitudinal < -halfLength || longitudinal >= halfLength
                        : Mathf.Abs(lateral) >= halfWidth + cellHalf - 0.01f
                          || Mathf.Abs(longitudinal) >= halfLength + cellHalf - 0.01f;
                    if (outside)
                    {
                        continue;
                    }

                    FieldCell cell = _cells[index];

                    if (!IsValid(operation, cell))
                    {
                        continue;
                    }

                    switch (operation)
                    {
                        case FieldOperation.Plow:
                            cell.Soil = SoilState.Plowed;
                            cell.CropId = null;
                            cell.GrowthHours = 0f;
                            cell.GrowthStage = 0;
                            cell.FertStage = 0;
                            cell.Weeds = 0f;
                            break;

                        case FieldOperation.Sow:
                            cell.Soil = SoilState.Sown;
                            cell.CropId = cropId;
                            cell.GrowthHours = 0f;
                            cell.GrowthStage = 0;
                            cell.FertStage = 0;
                            cell.Weeds = 0f;
                            cell.LastCropId = cropId;
                            break;

                        case FieldOperation.Fertilize:
                            cell.FertStage = (byte)Mathf.Min(2, cell.FertStage + 1);
                            break;

                        case FieldOperation.Harvest:
                            CropDefinition crop = _crops.Get(cell.CropId);
                            float liters = crop != null ? GetYield(cell, crop) : 0f;

                            if (liters > 0f)
                            {
                                harvested ??= new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
                                harvested.TryGetValue(cell.CropId, out float previous);
                                harvested[cell.CropId] = previous + liters;
                            }

                            Harvested?.Invoke(CellCenter(x, z), cell.CropId);
                            cell.LastCropId = cell.CropId;
                            cell.Soil = SoilState.Stubble;
                            cell.CropId = null;
                            cell.GrowthHours = 0f;
                            cell.GrowthStage = 0;
                            cell.FertStage = 0;
                            cell.Weeds = 0f;
                            cell.LimeHarvests = (byte)Mathf.Min(3, cell.LimeHarvests + 1);
                            break;
                    }

                    _cells[index] = cell;
                    applied++;
                    changedIndices?.Add(index);
                }
            }

            if (applied > 0)
            {
                Changed?.Invoke();
            }

            return applied;
        }

        public List<FieldCell> CaptureCells()
        {
            return new List<FieldCell>(_cells);
        }

        /// <summary>
        /// Replaces every cell from a save. The cell count must match the
        /// generated grid, otherwise the save is rejected.
        /// </summary>
        public bool RestoreCells(List<FieldCell> cells)
        {
            if (cells == null || cells.Count != _cells.Length)
            {
                return false;
            }

            for (int i = 0; i < _cells.Length; i++)
            {
                _cells[i] = cells[i];
            }

            Changed?.Invoke();
            return true;
        }

        /// <summary>Counts cells in a given soil state (smoke diagnostics).</summary>
        public int CountSoil(SoilState soil)
        {
            int count = 0;
            for (int i = 0; i < _cells.Length; i++)
            {
                if (_cells[i].Soil == soil)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>
        /// Effective growth hours until the earliest sown cell matures. Returns 0
        /// when there is nothing to wait for.
        /// </summary>
        public int HoursToMaturity()
        {
            int best = int.MaxValue;

            for (int i = 0; i < _cells.Length; i++)
            {
                FieldCell cell = _cells[i];
                if (cell.Soil != SoilState.Sown
                    || string.IsNullOrEmpty(cell.CropId)
                    || cell.GrowthStage >= GrowthStages - 1)
                {
                    continue;
                }

                CropDefinition crop = _crops.Get(cell.CropId);
                if (crop == null)
                {
                    continue;
                }

                float remaining = crop.GrowthHours - cell.GrowthHours;
                int hours = Mathf.Max(1, Mathf.CeilToInt(remaining));
                if (hours < best)
                {
                    best = hours;
                }
            }

            return best == int.MaxValue ? 0 : best;
        }

        public float GetYield(FieldCell cell, CropDefinition crop)
        {
            float baseLiters = crop.YieldPerCell(CellSize);
            float fertilizer = 1f + 0.225f * cell.FertStage;
            return baseLiters * fertilizer;
        }

        /// <summary>
        /// Adds effective growth hours to every sown cell.
        /// </summary>
        public void Grow(float effectiveHours)
        {
            if (effectiveHours <= 0f)
            {
                return;
            }

            bool changed = false;

            for (int i = 0; i < _cells.Length; i++)
            {
                FieldCell cell = _cells[i];

                if (cell.Soil != SoilState.Sown || string.IsNullOrEmpty(cell.CropId))
                {
                    continue;
                }

                CropDefinition crop = _crops.Get(cell.CropId);
                if (crop == null)
                {
                    continue;
                }

                cell.GrowthHours += effectiveHours;
                float stageLength = Mathf.Max(1f, crop.GrowthHours / 4f);
                byte stage = (byte)Mathf.Clamp(
                    Mathf.FloorToInt(cell.GrowthHours / stageLength), 0, 4);

                if (stage != cell.GrowthStage)
                {
                    cell.GrowthStage = stage;
                    changed = true;
                }

                _cells[i] = cell;
            }

            if (changed)
            {
                Changed?.Invoke();
            }
        }

        public string GetCellStateText(int x, int z)
        {
            if (!IsInside(x, z))
            {
                return "—";
            }

            FieldCell cell = _cells[z * CellsX + x];

            switch (cell.Soil)
            {
                case SoilState.Plowed:
                    return "вспахано";

                case SoilState.Stubble:
                    return "стерня";

                case SoilState.Sown:
                    CropDefinition crop = _crops.Get(cell.CropId);
                    if (crop == null)
                    {
                        return "посеяно";
                    }

                    string state = $"{crop.DisplayName} · стадия {cell.GrowthStage + 1}/{GrowthStages}";
                    if (cell.GrowthStage >= 4)
                    {
                        state += " · готово";
                    }

                    return state + $" · удобрено {cell.FertStage}/2";

                default:
                    return "—";
            }
        }
    }
}
