using GridTwin.Domain.Topology;

namespace GridTwin.Domain.Telemetry
{
    public interface ITelemetrySource
    {
        string DisplayName { get; }

        TelemetryFrame Next(double timeSeconds, EnergizationResult energization);
    }
}
