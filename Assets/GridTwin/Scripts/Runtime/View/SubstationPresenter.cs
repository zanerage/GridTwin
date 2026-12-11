using System;
using GridTwin.Domain.Alarms;
using GridTwin.Domain.Model;
using GridTwin.Domain.Session;
using GridTwin.Domain.Switching;
using GridTwin.Domain.Topology;
using GridTwin.Runtime.Core;

namespace GridTwin.Runtime.View
{
    public sealed class SubstationPresenter : IDisposable
    {
        #region State

        private readonly TwinSession session;
        private readonly SubstationView view;
        private readonly SelectionModel selection;

        #endregion

        #region Construction

        public SubstationPresenter(TwinSession session, SubstationView view, SelectionModel selection)
        {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
            this.view = view ?? throw new ArgumentNullException(nameof(view));
            this.selection = selection ?? throw new ArgumentNullException(nameof(selection));

            session.Switching.EnergizationChanged += OnEnergizationChanged;
            session.Switching.CommandProcessed += OnCommandProcessed;
            session.Alarms.AlarmChanged += OnAlarmChanged;
            selection.Changed += OnSelectionChanged;

            RefreshAll();
        }

        #endregion

        #region Public API

        public void RefreshAll()
        {
            foreach (var equipmentView in view.Equipment)
            {
                equipmentView.SetSwitchState(equipmentView.Equipment.SwitchState, false);
                equipmentView.SetAlarm(session.Alarms.SeverityOf(equipmentView.Id));
                equipmentView.SetSelected(equipmentView.Id == selection.SelectedId);
            }

            RefreshConductors(session.Energization);
        }

        public static ConductorState StateOf(Equipment equipment, EnergizationResult energization)
        {
            if (equipment.Type == EquipmentType.EarthingSwitch)
                return equipment.SwitchState == SwitchState.Closed ? ConductorState.Earthed : ConductorState.Dead;
            if (energization.IsEnergized(equipment.Id))
                return ConductorState.Live;
            if (energization.IsEarthed(equipment.Id))
                return ConductorState.Earthed;

            return ConductorState.Dead;
        }

        public static ConductorState StateOf(ConnectionView connection, EnergizationResult energization)
        {
            var from = connection.Connection.From;
            var to = connection.Connection.To;
            if (energization.IsEnergized(from) || energization.IsEnergized(to))
                return ConductorState.Live;
            if (energization.IsEarthed(from) || energization.IsEarthed(to))
                return ConductorState.Earthed;

            return ConductorState.Dead;
        }

        public void Dispose()
        {
            session.Switching.EnergizationChanged -= OnEnergizationChanged;
            session.Switching.CommandProcessed -= OnCommandProcessed;
            session.Alarms.AlarmChanged -= OnAlarmChanged;
            selection.Changed -= OnSelectionChanged;
        }

        #endregion

        #region Event Handlers

        private void OnEnergizationChanged(EnergizationResult energization)
        {
            RefreshConductors(energization);
        }

        private void OnCommandProcessed(SwitchingResult result)
        {
            if (result.Status != SwitchingStatus.Executed || !view.TryGet(result.EquipmentId, out var equipmentView))
                return;

            if (equipmentView.DisplayedSwitchState != result.TargetState)
                equipmentView.SetSwitchState(result.TargetState, false);

            equipmentView.SetConductorState(StateOf(equipmentView.Equipment, session.Energization));
        }

        private void OnAlarmChanged(AlarmChange change)
        {
            if (view.TryGet(change.Alarm.EquipmentId, out var equipmentView))
                equipmentView.SetAlarm(session.Alarms.SeverityOf(change.Alarm.EquipmentId));
        }

        private void OnSelectionChanged(string previous, string current)
        {
            if (view.TryGet(previous, out var previousView))
                previousView.SetSelected(false);
            if (view.TryGet(current, out var currentView))
                currentView.SetSelected(true);
        }

        #endregion

        #region Private Methods

        private void RefreshConductors(EnergizationResult energization)
        {
            foreach (var equipmentView in view.Equipment)
            {
                if (equipmentView.DisplayedSwitchState != equipmentView.Equipment.SwitchState)
                    equipmentView.SetSwitchState(equipmentView.Equipment.SwitchState, false);

                equipmentView.SetConductorState(StateOf(equipmentView.Equipment, energization));
            }

            foreach (var connection in view.Connections)
                connection.SetState(StateOf(connection, energization));
        }

        #endregion
    }
}
