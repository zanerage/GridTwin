using System;
using System.Collections.Generic;
using System.Linq;
using GridTwin.Domain.Common;
using GridTwin.Domain.Model;
using GridTwin.Domain.Topology;

namespace GridTwin.Domain.Switching
{
    public sealed class SwitchingService
    {
        #region Constants

        public const int MaxLogEntries = 200;

        #endregion

        #region Events

        public event Action<SwitchingResult> CommandProcessed;
        public event Action<EnergizationResult> EnergizationChanged;

        #endregion

        #region State

        private readonly SubstationModel model;
        private readonly IEnergizationAnalyzer analyzer;
        private readonly IReadOnlyList<IInterlockRule> rules;
        private readonly ISimulationClock clock;
        private readonly List<SwitchingResult> log = new List<SwitchingResult>();

        public EnergizationResult Energization { get; private set; }
        public IReadOnlyList<SwitchingResult> Log => log;
        public IReadOnlyList<IInterlockRule> Rules => rules;

        #endregion

        #region Construction

        public SwitchingService(
            SubstationModel model,
            IEnergizationAnalyzer analyzer,
            IEnumerable<IInterlockRule> rules,
            ISimulationClock clock)
        {
            this.model = model ?? throw new ArgumentNullException(nameof(model));
            this.analyzer = analyzer ?? throw new ArgumentNullException(nameof(analyzer));
            this.rules = (rules ?? Enumerable.Empty<IInterlockRule>()).ToList();
            this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
            Energization = analyzer.Analyze(model);
        }

        #endregion

        #region Public API

        public SwitchingResult Execute(SwitchCommand command)
        {
            if (!model.TryGet(command.EquipmentId, out var device))
                return Record(new SwitchingResult(SwitchingStatus.UnknownEquipment, command, "Unknown equipment.", clock.Seconds));

            if (!device.IsSwitchingDevice)
                return Record(new SwitchingResult(SwitchingStatus.NotASwitchingDevice, command, $"{device.Name} cannot be switched.", clock.Seconds));

            if (device.SwitchState == command.TargetState)
                return Record(new SwitchingResult(SwitchingStatus.NoChange, command, $"{device.Name} is already {Describe(command.TargetState)}.", clock.Seconds));

            if (command.Origin == CommandOrigin.Operator)
            {
                var context = new InterlockContext(model, device, command.TargetState, Energization);
                foreach (var rule in rules)
                {
                    var verdict = rule.Evaluate(context);
                    if (verdict.IsBlocked)
                        return Record(new SwitchingResult(SwitchingStatus.Blocked, command, verdict.Reason, clock.Seconds, rule.Name));
                }
            }

            model.ApplySwitchState(device.Id, command.TargetState);
            var result = Record(new SwitchingResult(SwitchingStatus.Executed, command, $"{device.Name} {Describe(command.TargetState)}.", clock.Seconds));
            Recalculate();
            return result;
        }

        public SwitchingResult Toggle(string equipmentId)
        {
            if (!model.TryGet(equipmentId, out var device))
                return Execute(SwitchCommand.Open(equipmentId));

            var target = device.SwitchState == SwitchState.Closed ? SwitchState.Open : SwitchState.Closed;
            return Execute(new SwitchCommand(equipmentId, target));
        }

        public SwitchingResult Trip(string breakerId)
        {
            if (model.TryGet(breakerId, out var device) && device.Type != EquipmentType.CircuitBreaker)
                return Record(new SwitchingResult(SwitchingStatus.NotASwitchingDevice, new SwitchCommand(breakerId, SwitchState.Open, CommandOrigin.Protection), "Only circuit breakers can trip.", clock.Seconds));

            return Execute(new SwitchCommand(breakerId, SwitchState.Open, CommandOrigin.Protection));
        }

        public void SetSourceAvailable(string infeedId, bool available)
        {
            model.SetSourceAvailable(infeedId, available);
            Recalculate();
        }

        public void ResetToInitialState()
        {
            model.ResetToInitialState();
            log.Clear();
            Recalculate();
        }

        public InterlockVerdict Preview(SwitchCommand command)
        {
            if (!model.TryGet(command.EquipmentId, out var device) || !device.IsSwitchingDevice)
                return InterlockVerdict.Blocked("Not a switching device.");

            var context = new InterlockContext(model, device, command.TargetState, Energization);
            foreach (var rule in rules)
            {
                var verdict = rule.Evaluate(context);
                if (verdict.IsBlocked)
                    return verdict;
            }

            return InterlockVerdict.Allowed;
        }

        #endregion

        #region Private Methods

        private SwitchingResult Record(SwitchingResult result)
        {
            log.Add(result);
            if (log.Count > MaxLogEntries)
                log.RemoveAt(0);

            CommandProcessed?.Invoke(result);
            return result;
        }

        private void Recalculate()
        {
            Energization = analyzer.Analyze(model);
            EnergizationChanged?.Invoke(Energization);
        }

        private static string Describe(SwitchState state)
        {
            return state == SwitchState.Closed ? "closed" : "open";
        }

        #endregion
    }
}
