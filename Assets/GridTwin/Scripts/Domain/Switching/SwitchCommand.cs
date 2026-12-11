using GridTwin.Domain.Model;

namespace GridTwin.Domain.Switching
{
    public enum CommandOrigin
    {
        Operator,
        Protection,
        System
    }

    public readonly struct SwitchCommand
    {
        #region State

        public string EquipmentId { get; }
        public SwitchState TargetState { get; }
        public CommandOrigin Origin { get; }

        #endregion

        #region Construction

        public SwitchCommand(string equipmentId, SwitchState targetState, CommandOrigin origin = CommandOrigin.Operator)
        {
            EquipmentId = equipmentId;
            TargetState = targetState;
            Origin = origin;
        }

        #endregion

        #region Factories

        public static SwitchCommand Open(string equipmentId)
        {
            return new SwitchCommand(equipmentId, SwitchState.Open);
        }

        public static SwitchCommand Close(string equipmentId)
        {
            return new SwitchCommand(equipmentId, SwitchState.Closed);
        }

        #endregion
    }
}
