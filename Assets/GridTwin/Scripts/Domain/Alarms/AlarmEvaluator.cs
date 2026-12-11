using System;
using System.Collections.Generic;
using System.Linq;
using GridTwin.Domain.Model;
using GridTwin.Domain.Telemetry;

namespace GridTwin.Domain.Alarms
{
    public sealed class AlarmEvaluator
    {
        #region Events

        public event Action<AlarmChange> AlarmChanged;

        #endregion

        #region State

        private readonly SubstationModel model;
        private readonly IReadOnlyList<AlarmThreshold> thresholds;
        private readonly Dictionary<(string, Quantity), Alarm> active = new Dictionary<(string, Quantity), Alarm>();

        public IEnumerable<Alarm> ActiveAlarms => active.Values.OrderByDescending(alarm => alarm.Severity).ThenBy(alarm => alarm.RaisedAtSeconds);
        public int ActiveCount => active.Count;

        #endregion

        #region Construction

        public AlarmEvaluator(SubstationModel model, IEnumerable<AlarmThreshold> thresholds)
        {
            this.model = model ?? throw new ArgumentNullException(nameof(model));
            this.thresholds = (thresholds ?? Enumerable.Empty<AlarmThreshold>()).ToList();
        }

        #endregion

        #region Public API

        public IReadOnlyList<AlarmChange> Evaluate(TelemetryFrame frame)
        {
            if (frame == null)
                throw new ArgumentNullException(nameof(frame));

            var changes = new List<AlarmChange>();
            foreach (var sample in frame.Samples)
            {
                if (!model.TryGet(sample.EquipmentId, out var equipment))
                    continue;

                var threshold = thresholds.FirstOrDefault(candidate => candidate.AppliesTo(equipment, sample.Quantity));
                if (threshold == null)
                    continue;

                var change = Apply(equipment, sample, threshold, frame.TimeSeconds);
                if (change.HasValue)
                    changes.Add(change.Value);
            }

            foreach (var change in changes)
                AlarmChanged?.Invoke(change);

            return changes;
        }

        public AlarmSeverity SeverityOf(string equipmentId)
        {
            var severity = AlarmSeverity.None;
            foreach (var alarm in active.Values)
            {
                if (alarm.EquipmentId == equipmentId && alarm.Severity > severity)
                    severity = alarm.Severity;
            }

            return severity;
        }

        public void Clear()
        {
            var cleared = active.Values.ToList();
            active.Clear();
            foreach (var alarm in cleared)
                AlarmChanged?.Invoke(new AlarmChange(alarm, AlarmChangeKind.Cleared));
        }

        public static AlarmSeverity Classify(double value, AlarmThreshold threshold, AlarmSeverity current)
        {
            if (value >= threshold.CriticalAbove)
                return AlarmSeverity.Critical;
            if (current == AlarmSeverity.Critical && value > threshold.CriticalAbove - threshold.Hysteresis)
                return AlarmSeverity.Critical;
            if (value >= threshold.WarningAbove)
                return AlarmSeverity.Warning;
            if (current != AlarmSeverity.None && value > threshold.WarningAbove - threshold.Hysteresis)
                return AlarmSeverity.Warning;

            return AlarmSeverity.None;
        }

        #endregion

        #region Private Methods

        private AlarmChange? Apply(Equipment equipment, TelemetrySample sample, AlarmThreshold threshold, double timeSeconds)
        {
            var key = (equipment.Id, sample.Quantity);
            active.TryGetValue(key, out var existing);
            var currentSeverity = existing?.Severity ?? AlarmSeverity.None;
            var newSeverity = Classify(sample.Value, threshold, currentSeverity);

            if (existing != null)
                existing.Value = sample.Value;

            if (newSeverity == currentSeverity)
                return null;

            if (newSeverity == AlarmSeverity.None)
            {
                active.Remove(key);
                return new AlarmChange(existing, AlarmChangeKind.Cleared);
            }

            if (existing == null)
            {
                var alarm = new Alarm(equipment.Id, equipment.Name, sample.Quantity, newSeverity, sample.Value, timeSeconds);
                active.Add(key, alarm);
                return new AlarmChange(alarm, AlarmChangeKind.Raised);
            }

            existing.Severity = newSeverity;
            return new AlarmChange(existing, newSeverity > currentSeverity ? AlarmChangeKind.Escalated : AlarmChangeKind.Downgraded);
        }

        #endregion
    }
}
