namespace GridTwin.Domain.Model
{
    public enum EquipmentType
    {
        Infeed,
        Busbar,
        CircuitBreaker,
        Disconnector,
        EarthingSwitch,
        PowerTransformer,
        CurrentTransformer,
        VoltageTransformer,
        SurgeArrester,
        Feeder
    }

    public static class EquipmentTypeExtensions
    {
        #region Public API

        public static bool IsSwitchingDevice(this EquipmentType type)
        {
            return type == EquipmentType.CircuitBreaker
                || type == EquipmentType.Disconnector
                || type == EquipmentType.EarthingSwitch;
        }

        public static bool CarriesLoadCurrent(this EquipmentType type)
        {
            return type == EquipmentType.Infeed
                || type == EquipmentType.CircuitBreaker
                || type == EquipmentType.Disconnector
                || type == EquipmentType.CurrentTransformer
                || type == EquipmentType.PowerTransformer
                || type == EquipmentType.Feeder;
        }

        #endregion
    }
}
