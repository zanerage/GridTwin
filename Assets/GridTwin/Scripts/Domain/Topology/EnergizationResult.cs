using System;
using System.Collections.Generic;

namespace GridTwin.Domain.Topology
{
    public sealed class EnergizationResult
    {
        #region State

        private readonly HashSet<string> energized;
        private readonly HashSet<string> earthed;

        public IReadOnlyCollection<string> Energized => energized;
        public IReadOnlyCollection<string> Earthed => earthed;
        public int EnergizedCount => energized.Count;

        public static EnergizationResult Empty { get; } = new EnergizationResult(Array.Empty<string>(), Array.Empty<string>());

        #endregion

        #region Construction

        public EnergizationResult(IEnumerable<string> energizedIds, IEnumerable<string> earthedIds)
        {
            energized = new HashSet<string>(energizedIds, StringComparer.Ordinal);
            earthed = new HashSet<string>(earthedIds, StringComparer.Ordinal);
        }

        #endregion

        #region Public API

        public bool IsEnergized(string equipmentId)
        {
            return equipmentId != null && energized.Contains(equipmentId);
        }

        public bool IsEarthed(string equipmentId)
        {
            return equipmentId != null && earthed.Contains(equipmentId);
        }

        public bool HasEarthFault()
        {
            return energized.Overlaps(earthed);
        }

        #endregion
    }
}
