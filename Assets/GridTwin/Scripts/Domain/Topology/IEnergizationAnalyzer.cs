using GridTwin.Domain.Model;

namespace GridTwin.Domain.Topology
{
    public interface IEnergizationAnalyzer
    {
        EnergizationResult Analyze(SubstationModel model);
    }
}
