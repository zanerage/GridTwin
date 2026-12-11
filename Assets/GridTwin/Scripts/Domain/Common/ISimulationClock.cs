namespace GridTwin.Domain.Common
{
    public interface ISimulationClock
    {
        double Seconds { get; }
    }

    public sealed class ManualClock : ISimulationClock
    {
        #region State

        public double Seconds { get; private set; }

        #endregion

        #region Public API

        public void Advance(double seconds)
        {
            if (seconds > 0d)
                Seconds += seconds;
        }

        public void Set(double seconds)
        {
            Seconds = seconds;
        }

        #endregion
    }
}
