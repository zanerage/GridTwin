using System;
using System.Linq;
using GridTwin.Domain.Model;

namespace GridTwin.Domain.Import
{
    public static class SubstationMapper
    {
        #region Public API

        public static SubstationModel ToModel(SubstationDocument document)
        {
            if (document == null)
                throw new ArgumentNullException(nameof(document));

            var equipment = document.equipment.Select(ToEquipment);
            var connections = document.connections.Select(record => new Connection(record.from, record.to));
            return new SubstationModel(document.name, equipment, connections);
        }

        #endregion

        #region Private Methods

        private static Equipment ToEquipment(EquipmentRecord record)
        {
            SubstationValidator.TryParseType(record.type, out var type);
            SubstationValidator.TryParseState(record.state, out var state);

            return new Equipment(
                record.id,
                record.name,
                type,
                record.bay,
                record.voltageKv,
                new GridPosition(record.x, record.y, record.z),
                record.rotation,
                record.length,
                record.ratedCurrentA,
                record.ratedPowerMva,
                state);
        }

        #endregion
    }
}
