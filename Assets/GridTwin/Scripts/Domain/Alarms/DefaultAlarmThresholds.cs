using System.Collections.Generic;
using GridTwin.Domain.Model;
using GridTwin.Domain.Telemetry;

namespace GridTwin.Domain.Alarms
{
    public static class DefaultAlarmThresholds
    {
        #region Public API

        public static IReadOnlyList<AlarmThreshold> Create()
        {
            return new[]
            {
                new AlarmThreshold(Quantity.TemperatureCelsius, EquipmentType.PowerTransformer, 85d, 100d, 3d),
                new AlarmThreshold(Quantity.LoadingPercent, EquipmentType.PowerTransformer, 100d, 120d, 3d),
                new AlarmThreshold(Quantity.LoadingPercent, EquipmentType.Feeder, 100d, 120d, 3d)
            };
        }

        #endregion
    }
}
