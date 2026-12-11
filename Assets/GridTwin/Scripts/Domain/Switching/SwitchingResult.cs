using GridTwin.Domain.Model;

namespace GridTwin.Domain.Switching
{
    public enum SwitchingStatus
    {
        Executed,
        Blocked,
        NoChange,
        UnknownEquipment,
        NotASwitchingDevice
    }

    public sealed class SwitchingResult
    {
        #region State

        public SwitchingStatus Status { get; }
        public string EquipmentId { get; }
        public SwitchState TargetState { get; }
        public CommandOrigin Origin { get; }
        public string Message { get; }
        public string BlockingRule { get; }
        public double TimeSeconds { get; }

        public bool Succeeded => Status == SwitchingStatus.Executed;

        #endregion

        #region Construction

        public SwitchingResult(
            SwitchingStatus status,
            SwitchCommand command,
            string message,
            double timeSeconds,
            string blockingRule = null)
        {
            Status = status;
            EquipmentId = command.EquipmentId;
            TargetState = command.TargetState;
            Origin = command.Origin;
            Message = message ?? string.Empty;
            TimeSeconds = timeSeconds;
            BlockingRule = blockingRule ?? string.Empty;
        }

        #endregion

        #region Overrides

        public override string ToString()
        {
            return $"[{Status}] {EquipmentId} -> {TargetState}: {Message}";
        }

        #endregion
    }
}
