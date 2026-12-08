namespace Farm3D.Fields
{
    /// <summary>
    /// The four hand tools available in the Stage 2 vertical slice.
    /// </summary>
    public enum FieldTool
    {
        Plow = 0,
        Sow = 1,
        Fertilize = 2,
        Harvest = 3
    }

    /// <summary>
    /// Russian UI names and mapping to the field operation enum.
    /// </summary>
    public static class FieldToolInfo
    {
        public static string Name(FieldTool tool)
        {
            switch (tool)
            {
                case FieldTool.Plow:
                    return "Плуг";
                case FieldTool.Sow:
                    return "Сеялка";
                case FieldTool.Fertilize:
                    return "Удобрение";
                case FieldTool.Harvest:
                    return "Уборка";
                default:
                    return "—";
            }
        }

        public static string PastTense(FieldTool tool)
        {
            switch (tool)
            {
                case FieldTool.Plow:
                    return "Вспахано";
                case FieldTool.Sow:
                    return "Посеяно";
                case FieldTool.Fertilize:
                    return "Удобрено";
                case FieldTool.Harvest:
                    return "Убрано";
                default:
                    return "Готово";
            }
        }

        public static FieldOperation ToOperation(FieldTool tool)
        {
            switch (tool)
            {
                case FieldTool.Plow:
                    return FieldOperation.Plow;
                case FieldTool.Sow:
                    return FieldOperation.Sow;
                case FieldTool.Fertilize:
                    return FieldOperation.Fertilize;
                case FieldTool.Harvest:
                    return FieldOperation.Harvest;
                default:
                    return FieldOperation.Plow;
            }
        }
    }
}
