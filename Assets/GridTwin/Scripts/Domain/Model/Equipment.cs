using System;

namespace GridTwin.Domain.Model
{
    public sealed class Equipment
    {
        #region State

        public string Id { get; }
        public string Name { get; }
        public EquipmentType Type { get; }
        public string Bay { get; }
        public float VoltageKv { get; }
        public GridPosition Position { get; }
        public float RotationDegrees { get; }
        public float LengthMeters { get; }
        public float RatedCurrentAmps { get; }
        public float RatedPowerMva { get; }
        public SwitchState SwitchState { get; private set; }

        public bool IsSwitchingDevice => Type.IsSwitchingDevice();

        #endregion

        #region Construction

        public Equipment(
            string id,
            string name,
            EquipmentType type,
            string bay,
            float voltageKv,
            GridPosition position,
            float rotationDegrees = 0f,
            float lengthMeters = 0f,
            float ratedCurrentAmps = 0f,
            float ratedPowerMva = 0f,
            SwitchState switchState = SwitchState.Closed)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("Equipment id is required.", nameof(id));

            Id = id;
            Name = string.IsNullOrWhiteSpace(name) ? id : name;
            Type = type;
            Bay = bay ?? string.Empty;
            VoltageKv = voltageKv;
            Position = position;
            RotationDegrees = rotationDegrees;
            LengthMeters = lengthMeters;
            RatedCurrentAmps = ratedCurrentAmps;
            RatedPowerMva = ratedPowerMva;
            SwitchState = type.IsSwitchingDevice() ? switchState : SwitchState.Closed;
        }

        #endregion

        #region Internal API

        internal void ApplySwitchState(SwitchState state)
        {
            if (!IsSwitchingDevice)
                throw new InvalidOperationException($"Equipment '{Id}' is not a switching device.");

            SwitchState = state;
        }

        #endregion

        #region Overrides

        public override string ToString()
        {
            return $"{Type} {Id}";
        }

        #endregion
    }
}
