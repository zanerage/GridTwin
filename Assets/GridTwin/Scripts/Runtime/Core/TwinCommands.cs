using System;
using GridTwin.Domain.Model;
using GridTwin.Domain.Protection;
using GridTwin.Domain.Session;
using GridTwin.Domain.Switching;

namespace GridTwin.Runtime.Core
{
    public sealed class TwinCommands : IDisposable
    {
        #region Events

        public event Action<string> StatusChanged;

        #endregion

        #region State

        private readonly TwinSession session;
        private readonly SelectionModel selection;

        public string LastStatus { get; private set; } = "Ready.";

        #endregion

        #region Construction

        public TwinCommands(TwinSession session, SelectionModel selection)
        {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
            this.selection = selection ?? throw new ArgumentNullException(nameof(selection));
            session.Protection.Tripped += OnProtectionTripped;
        }

        #endregion

        #region Public API

        public SwitchingResult Operate(string equipmentId)
        {
            if (string.IsNullOrEmpty(equipmentId))
            {
                Publish("Select a switching device first.");
                return null;
            }

            var result = session.Switching.Toggle(equipmentId);
            Publish(result.Succeeded ? result.Message : $"Blocked: {result.Message}");
            return result;
        }

        public SwitchingResult OperateSelected()
        {
            return Operate(selection.SelectedId);
        }

        public bool InjectFaultOnSelected()
        {
            var id = selection.SelectedId;
            if (!session.Model.TryGet(id, out var equipment))
            {
                Publish("Select a feeder or transformer to inject a fault.");
                return false;
            }

            var injected = session.InjectDefaultFault(id);
            Publish(injected
                ? $"Fault injected on {equipment.Name}."
                : equipment.Type == EquipmentType.Feeder || equipment.Type == EquipmentType.PowerTransformer
                    ? $"{equipment.Name} already has a fault."
                    : "Faults can be injected on feeders and transformers.");
            return injected;
        }

        public bool ToggleSourceOfSelected()
        {
            var id = selection.SelectedId;
            if (!session.Model.TryGet(id, out var equipment) || equipment.Type != EquipmentType.Infeed)
            {
                Publish("Select an incoming line to simulate a remote outage.");
                return false;
            }

            var available = !session.Model.IsSourceAvailable(id);
            session.Switching.SetSourceAvailable(id, available);
            Publish(available ? $"{equipment.Name} restored at the remote end." : $"{equipment.Name} switched off at the remote end.");
            return true;
        }

        public void ClearFaults()
        {
            session.ClearFaults();
            Publish("All simulated faults cleared.");
        }

        public void Reset()
        {
            session.Reset();
            selection.Clear();
            Publish("Substation reset to the initial switching state.");
        }

        public void Dispose()
        {
            session.Protection.Tripped -= OnProtectionTripped;
        }

        #endregion

        #region Private Methods

        private void OnProtectionTripped(ProtectionTrip trip)
        {
            var breaker = session.Model.TryGet(trip.BreakerId, out var equipment) ? equipment.Name : trip.BreakerId;
            Publish($"PROTECTION TRIP: {trip.Reason}. {breaker} opened.");
        }

        private void Publish(string message)
        {
            LastStatus = message;
            StatusChanged?.Invoke(message);
        }

        #endregion
    }
}
