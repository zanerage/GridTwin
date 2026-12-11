using System.Collections.Generic;
using System.Linq;
using GridTwin.Domain.Model;

namespace GridTwin.Domain.Switching
{
    public sealed class DisconnectorOffLoadRule : IInterlockRule
    {
        #region Public API

        public string Name => "Disconnector off-load";

        public InterlockVerdict Evaluate(InterlockContext context)
        {
            if (context.Device.Type != EquipmentType.Disconnector)
                return InterlockVerdict.Allowed;

            var closedBreaker = InterlockQueries.RelatedDevices(context.Model, context.Device, EquipmentType.CircuitBreaker)
                .FirstOrDefault(breaker => breaker.SwitchState == SwitchState.Closed);

            return closedBreaker == null
                ? InterlockVerdict.Allowed
                : InterlockVerdict.Blocked($"Open circuit breaker {closedBreaker.Name} first. Disconnectors cannot switch load current.");
        }

        #endregion
    }

    public sealed class EarthingSwitchDeadConductorRule : IInterlockRule
    {
        #region Public API

        public string Name => "Earthing on dead conductor";

        public InterlockVerdict Evaluate(InterlockContext context)
        {
            if (context.Device.Type != EquipmentType.EarthingSwitch || context.TargetState != SwitchState.Closed)
                return InterlockVerdict.Allowed;

            var liveNeighbour = context.Model.NeighboursOf(context.Device.Id)
                .FirstOrDefault(context.Energization.IsEnergized);

            return liveNeighbour == null
                ? InterlockVerdict.Allowed
                : InterlockVerdict.Blocked($"{context.Model.Get(liveNeighbour).Name} is energized. Isolate it before earthing.");
        }

        #endregion
    }

    public sealed class CloseOntoEarthRule : IInterlockRule
    {
        #region Public API

        public string Name => "No closing onto earth";

        public InterlockVerdict Evaluate(InterlockContext context)
        {
            var type = context.Device.Type;
            if (context.TargetState != SwitchState.Closed)
                return InterlockVerdict.Allowed;
            if (type != EquipmentType.CircuitBreaker && type != EquipmentType.Disconnector)
                return InterlockVerdict.Allowed;

            var closedEarth = InterlockQueries.RelatedDevices(context.Model, context.Device, EquipmentType.EarthingSwitch)
                .FirstOrDefault(earth => earth.SwitchState == SwitchState.Closed);

            return closedEarth == null
                ? InterlockVerdict.Allowed
                : InterlockVerdict.Blocked($"Earthing switch {closedEarth.Name} is closed. Open it before closing {context.Device.Name}.");
        }

        #endregion
    }

    public static class InterlockQueries
    {
        #region Public API

        public static IEnumerable<Equipment> RelatedDevices(SubstationModel model, Equipment device, EquipmentType type)
        {
            if (!string.IsNullOrEmpty(device.Bay))
                return model.InBay(device.Bay).Where(item => item.Type == type && item.Id != device.Id);

            return model.NeighboursOf(device.Id)
                .Select(model.Get)
                .Where(item => item.Type == type);
        }

        public static IReadOnlyList<IInterlockRule> DefaultRules()
        {
            return new IInterlockRule[]
            {
                new DisconnectorOffLoadRule(),
                new EarthingSwitchDeadConductorRule(),
                new CloseOntoEarthRule()
            };
        }

        #endregion
    }
}
