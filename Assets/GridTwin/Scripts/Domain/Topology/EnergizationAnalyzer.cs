using System;
using System.Collections.Generic;
using System.Linq;
using GridTwin.Domain.Model;

namespace GridTwin.Domain.Topology
{
    public sealed class EnergizationAnalyzer : IEnergizationAnalyzer
    {
        #region Public API

        public EnergizationResult Analyze(SubstationModel model)
        {
            if (model == null)
                throw new ArgumentNullException(nameof(model));

            var sources = model.OfType(EquipmentType.Infeed)
                .Where(infeed => model.IsSourceAvailable(infeed.Id))
                .Select(infeed => infeed.Id);

            var earthingPoints = model.OfType(EquipmentType.EarthingSwitch)
                .Where(device => device.SwitchState == SwitchState.Closed)
                .SelectMany(device => model.NeighboursOf(device.Id));

            var energized = Flood(model, sources);
            var earthed = Flood(model, earthingPoints);
            return new EnergizationResult(energized, earthed);
        }

        public static bool Conducts(Equipment equipment)
        {
            switch (equipment.Type)
            {
                case EquipmentType.EarthingSwitch:
                    return false;
                case EquipmentType.CircuitBreaker:
                case EquipmentType.Disconnector:
                    return equipment.SwitchState == SwitchState.Closed;
                default:
                    return true;
            }
        }

        #endregion

        #region Private Methods

        private static HashSet<string> Flood(SubstationModel model, IEnumerable<string> startIds)
        {
            var visited = new HashSet<string>(StringComparer.Ordinal);
            var queue = new Queue<string>();

            foreach (var id in startIds)
            {
                if (!model.TryGet(id, out var start) || start.Type == EquipmentType.EarthingSwitch || !visited.Add(id))
                    continue;

                if (Conducts(start))
                    queue.Enqueue(id);
            }

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                foreach (var neighbourId in model.NeighboursOf(current))
                {
                    if (visited.Contains(neighbourId))
                        continue;

                    var neighbour = model.Get(neighbourId);
                    if (!Conducts(neighbour))
                        continue;

                    visited.Add(neighbourId);
                    queue.Enqueue(neighbourId);
                }
            }

            return visited;
        }

        #endregion
    }
}
