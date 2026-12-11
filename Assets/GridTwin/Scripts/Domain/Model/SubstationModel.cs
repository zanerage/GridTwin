using System;
using System.Collections.Generic;
using System.Linq;

namespace GridTwin.Domain.Model
{
    public sealed class SubstationModel
    {
        #region State

        private readonly Dictionary<string, Equipment> equipmentById;
        private readonly Dictionary<string, List<string>> neighboursById;
        private readonly List<Equipment> orderedEquipment;
        private readonly List<Connection> connections;
        private readonly Dictionary<string, SwitchState> initialSwitchStates;
        private readonly HashSet<string> unavailableSources = new HashSet<string>();

        public string Name { get; }
        public IReadOnlyList<Equipment> Equipment => orderedEquipment;
        public IReadOnlyList<Connection> Connections => connections;
        public int Count => orderedEquipment.Count;

        #endregion

        #region Construction

        public SubstationModel(string name, IEnumerable<Equipment> equipment, IEnumerable<Connection> connectionList)
        {
            if (equipment == null)
                throw new ArgumentNullException(nameof(equipment));
            if (connectionList == null)
                throw new ArgumentNullException(nameof(connectionList));

            Name = string.IsNullOrWhiteSpace(name) ? "Substation" : name;
            orderedEquipment = equipment.ToList();
            equipmentById = new Dictionary<string, Equipment>(StringComparer.Ordinal);
            neighboursById = new Dictionary<string, List<string>>(StringComparer.Ordinal);

            foreach (var item in orderedEquipment)
            {
                if (equipmentById.ContainsKey(item.Id))
                    throw new ArgumentException($"Duplicate equipment id '{item.Id}'.", nameof(equipment));

                equipmentById.Add(item.Id, item);
                neighboursById.Add(item.Id, new List<string>());
            }

            connections = new List<Connection>();
            foreach (var connection in connectionList)
            {
                if (!equipmentById.ContainsKey(connection.From) || !equipmentById.ContainsKey(connection.To))
                    throw new ArgumentException($"Connection '{connection}' references unknown equipment.", nameof(connectionList));
                if (connection.From == connection.To)
                    throw new ArgumentException($"Connection '{connection}' connects equipment to itself.", nameof(connectionList));
                if (connections.Contains(connection))
                    continue;

                connections.Add(connection);
                neighboursById[connection.From].Add(connection.To);
                neighboursById[connection.To].Add(connection.From);
            }

            initialSwitchStates = orderedEquipment
                .Where(item => item.IsSwitchingDevice)
                .ToDictionary(item => item.Id, item => item.SwitchState, StringComparer.Ordinal);
        }

        #endregion

        #region Public API

        public bool Contains(string id)
        {
            return id != null && equipmentById.ContainsKey(id);
        }

        public bool TryGet(string id, out Equipment equipment)
        {
            if (id == null)
            {
                equipment = null;
                return false;
            }

            return equipmentById.TryGetValue(id, out equipment);
        }

        public Equipment Get(string id)
        {
            if (!TryGet(id, out var equipment))
                throw new KeyNotFoundException($"Unknown equipment id '{id}'.");

            return equipment;
        }

        public IReadOnlyList<string> NeighboursOf(string id)
        {
            return neighboursById.TryGetValue(id, out var neighbours) ? neighbours : (IReadOnlyList<string>)Array.Empty<string>();
        }

        public IEnumerable<Equipment> InBay(string bay)
        {
            if (string.IsNullOrEmpty(bay))
                return Enumerable.Empty<Equipment>();

            return orderedEquipment.Where(item => item.Bay == bay);
        }

        public IEnumerable<Equipment> OfType(EquipmentType type)
        {
            return orderedEquipment.Where(item => item.Type == type);
        }

        public bool IsSourceAvailable(string infeedId)
        {
            return !unavailableSources.Contains(infeedId);
        }

        public void SetSourceAvailable(string infeedId, bool available)
        {
            var infeed = Get(infeedId);
            if (infeed.Type != EquipmentType.Infeed)
                throw new InvalidOperationException($"Equipment '{infeedId}' is not an infeed.");

            if (available)
                unavailableSources.Remove(infeedId);
            else
                unavailableSources.Add(infeedId);
        }

        public void ResetToInitialState()
        {
            foreach (var pair in initialSwitchStates)
                equipmentById[pair.Key].ApplySwitchState(pair.Value);

            unavailableSources.Clear();
        }

        #endregion

        #region Internal API

        internal void ApplySwitchState(string id, SwitchState state)
        {
            Get(id).ApplySwitchState(state);
        }

        #endregion
    }
}
