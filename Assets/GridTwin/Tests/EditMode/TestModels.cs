using System.Collections.Generic;
using GridTwin.Domain.Common;
using GridTwin.Domain.Model;
using GridTwin.Domain.Switching;
using GridTwin.Domain.Topology;

namespace GridTwin.Tests.EditMode
{
    public static class TestModels
    {
        #region Public API

        public static SubstationModel Radial()
        {
            var equipment = new List<Equipment>
            {
                new Equipment("IN", "Incoming line", EquipmentType.Infeed, "L", 110f, new GridPosition(0f, 0f, 30f), ratedCurrentAmps: 1000f),
                new Equipment("L_DS", "Line disconnector", EquipmentType.Disconnector, "L", 110f, new GridPosition(0f, 0f, 25f)),
                new Equipment("L_CT", "Line CT", EquipmentType.CurrentTransformer, "L", 110f, new GridPosition(0f, 0f, 20f)),
                new Equipment("L_ES", "Line earth", EquipmentType.EarthingSwitch, "L", 110f, new GridPosition(3f, 0f, 20f), switchState: SwitchState.Open),
                new Equipment("L_CB", "Line breaker", EquipmentType.CircuitBreaker, "L", 110f, new GridPosition(0f, 0f, 15f)),
                new Equipment("BUS", "Busbar", EquipmentType.Busbar, string.Empty, 110f, new GridPosition(0f, 0f, 10f), lengthMeters: 20f),
                new Equipment("T", "Transformer", EquipmentType.PowerTransformer, "T", 110f, new GridPosition(0f, 0f, 0f), ratedPowerMva: 10f),
                new Equipment("F_CB", "Feeder breaker", EquipmentType.CircuitBreaker, "F", 20f, new GridPosition(0f, 0f, -8f)),
                new Equipment("F", "Feeder", EquipmentType.Feeder, "F", 20f, new GridPosition(0f, 0f, -14f), ratedCurrentAmps: 100f)
            };

            var connections = new[]
            {
                new Connection("IN", "L_DS"),
                new Connection("L_DS", "L_CT"),
                new Connection("L_CT", "L_ES"),
                new Connection("L_CT", "L_CB"),
                new Connection("L_CB", "BUS"),
                new Connection("BUS", "T"),
                new Connection("T", "F_CB"),
                new Connection("F_CB", "F")
            };

            return new SubstationModel("Radial test", equipment, connections);
        }

        public static SwitchingService Switching(SubstationModel model, ManualClock clock = null)
        {
            return new SwitchingService(model, new EnergizationAnalyzer(), InterlockQueries.DefaultRules(), clock ?? new ManualClock());
        }

        #endregion
    }
}
