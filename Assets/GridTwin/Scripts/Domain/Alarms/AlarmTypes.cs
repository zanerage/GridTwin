using GridTwin.Domain.Model;
using GridTwin.Domain.Telemetry;

namespace GridTwin.Domain.Alarms
{
    public enum AlarmSeverity
    {
        None,
        Warning,
        Critical
    }

    public enum AlarmChangeKind
    {
        Raised,
        Escalated,
        Downgraded,
        Cleared
    }

    public sealed class AlarmThreshold
    {
        #region State

        public Quantity Quantity { get; }
        public EquipmentType? EquipmentType { get; }
        public double WarningAbove { get; }
        public double CriticalAbove { get; }
        public double Hysteresis { get; }

        #endregion

        #region Construction

        public AlarmThreshold(Quantity quantity, EquipmentType? equipmentType, double warningAbove, double criticalAbove, double hysteresis)
        {
            Quantity = quantity;
            EquipmentType = equipmentType;
            WarningAbove = warningAbove;
            CriticalAbove = criticalAbove < warningAbove ? warningAbove : criticalAbove;
            Hysteresis = hysteresis < 0d ? 0d : hysteresis;
        }

        #endregion

        #region Public API

        public bool AppliesTo(Equipment equipment, Quantity quantity)
        {
            return quantity == Quantity && (!EquipmentType.HasValue || EquipmentType.Value == equipment.Type);
        }

        #endregion
    }

    public sealed class Alarm
    {
        #region State

        public string EquipmentId { get; }
        public string EquipmentName { get; }
        public Quantity Quantity { get; }
        public AlarmSeverity Severity { get; internal set; }
        public double Value { get; internal set; }
        public double RaisedAtSeconds { get; }

        public string Message => $"{EquipmentName}: {QuantityFormat.Label(Quantity)} {QuantityFormat.Format(Quantity, Value)}";

        #endregion

        #region Construction

        public Alarm(string equipmentId, string equipmentName, Quantity quantity, AlarmSeverity severity, double value, double raisedAtSeconds)
        {
            EquipmentId = equipmentId;
            EquipmentName = equipmentName;
            Quantity = quantity;
            Severity = severity;
            Value = value;
            RaisedAtSeconds = raisedAtSeconds;
        }

        #endregion
    }

    public readonly struct AlarmChange
    {
        #region State

        public Alarm Alarm { get; }
        public AlarmChangeKind Kind { get; }

        #endregion

        #region Construction

        public AlarmChange(Alarm alarm, AlarmChangeKind kind)
        {
            Alarm = alarm;
            Kind = kind;
        }

        #endregion
    }
}
