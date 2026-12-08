using System;

namespace Farm3D.Fields
{
    public enum SoilState
    {
        Stubble = 0,
        Plowed = 1,
        Sown = 2
    }

    public enum FieldOperation
    {
        Plow = 0,
        Sow = 1,
        Fertilize = 2,
        Harvest = 3
    }

    /// <summary>
    /// One 4x4 m field cell. Kept serializable for future save/load support.
    /// </summary>
    [Serializable]
    public struct FieldCell
    {
        public SoilState Soil;
        public string CropId;
        public float GrowthHours;
        public byte GrowthStage;
        public byte FertStage;
        public float Weeds;
        public byte LimeHarvests;
        public bool Mulched;
        public bool Rolled;
        public bool HerbicideUsed;
        public string LastCropId;
        public float RemainingYieldL;

        public static FieldCell CreateStubble()
        {
            return new FieldCell
            {
                Soil = SoilState.Stubble,
                GrowthStage = 0,
                FertStage = 0,
                Weeds = 0f
            };
        }
    }
}
