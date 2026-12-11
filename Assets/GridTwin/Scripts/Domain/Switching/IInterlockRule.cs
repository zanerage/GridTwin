using GridTwin.Domain.Model;
using GridTwin.Domain.Topology;

namespace GridTwin.Domain.Switching
{
    public interface IInterlockRule
    {
        string Name { get; }

        InterlockVerdict Evaluate(InterlockContext context);
    }

    public readonly struct InterlockContext
    {
        #region State

        public SubstationModel Model { get; }
        public Equipment Device { get; }
        public SwitchState TargetState { get; }
        public EnergizationResult Energization { get; }

        #endregion

        #region Construction

        public InterlockContext(SubstationModel model, Equipment device, SwitchState targetState, EnergizationResult energization)
        {
            Model = model;
            Device = device;
            TargetState = targetState;
            Energization = energization;
        }

        #endregion
    }

    public readonly struct InterlockVerdict
    {
        #region State

        public bool IsBlocked { get; }
        public string Reason { get; }

        public static InterlockVerdict Allowed => new InterlockVerdict(false, string.Empty);

        #endregion

        #region Construction

        private InterlockVerdict(bool isBlocked, string reason)
        {
            IsBlocked = isBlocked;
            Reason = reason;
        }

        #endregion

        #region Factories

        public static InterlockVerdict Blocked(string reason)
        {
            return new InterlockVerdict(true, reason);
        }

        #endregion
    }
}
