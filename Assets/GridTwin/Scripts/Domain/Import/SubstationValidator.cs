using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using GridTwin.Domain.Model;

namespace GridTwin.Domain.Import
{
    public sealed class SubstationValidator
    {
        #region State

        private static readonly Regex IdPattern = new Regex("^[A-Za-z0-9_-]+$", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(50));

        #endregion

        #region Public API

        public ValidationReport Validate(SubstationDocument document)
        {
            var report = new ValidationReport();
            if (document == null)
            {
                report.AddError(string.Empty, "Document is empty or not valid JSON.");
                return report;
            }

            if (document.schemaVersion != ImportLimits.SupportedSchemaVersion)
                report.AddError("schemaVersion", $"Unsupported schema version {document.schemaVersion}. Expected {ImportLimits.SupportedSchemaVersion}.");

            ValidateText(report, "name", document.name, ImportLimits.MaxNameLength, true);

            var ids = ValidateEquipment(report, document.equipment);
            ValidateConnections(report, document.connections, ids);
            return report;
        }

        public static bool TryParseType(string value, out EquipmentType type)
        {
            type = default;
            if (string.IsNullOrWhiteSpace(value) || !Enum.TryParse(value, true, out type))
                return false;

            return Enum.IsDefined(typeof(EquipmentType), type) && !int.TryParse(value, out _);
        }

        public static bool TryParseState(string value, out SwitchState state)
        {
            state = SwitchState.Closed;
            if (string.IsNullOrEmpty(value))
                return true;

            if (string.Equals(value, "open", StringComparison.OrdinalIgnoreCase))
            {
                state = SwitchState.Open;
                return true;
            }

            return string.Equals(value, "closed", StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsValidId(string id)
        {
            return !string.IsNullOrEmpty(id) && id.Length <= ImportLimits.MaxIdLength && IdPattern.IsMatch(id);
        }

        #endregion

        #region Private Methods

        private static HashSet<string> ValidateEquipment(ValidationReport report, EquipmentRecord[] equipment)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            if (equipment == null || equipment.Length == 0)
            {
                report.AddError("equipment", "At least one equipment item is required.");
                return ids;
            }

            if (equipment.Length > ImportLimits.MaxEquipment)
            {
                report.AddError("equipment", $"Too many equipment items ({equipment.Length}). Limit is {ImportLimits.MaxEquipment}.");
                return ids;
            }

            var hasInfeed = false;
            for (var index = 0; index < equipment.Length; index++)
            {
                var path = $"equipment[{index}]";
                var record = equipment[index];
                if (record == null)
                {
                    report.AddError(path, "Entry is null.");
                    continue;
                }

                if (!IsValidId(record.id))
                    report.AddError($"{path}.id", $"Id must be 1-{ImportLimits.MaxIdLength} characters of A-Z, a-z, 0-9, '_' or '-'.");
                else if (!ids.Add(record.id))
                    report.AddError($"{path}.id", $"Duplicate id '{record.id}'.");

                ValidateText(report, $"{path}.name", record.name, ImportLimits.MaxNameLength, false);
                ValidateText(report, $"{path}.bay", record.bay, ImportLimits.MaxIdLength, false);

                if (!TryParseType(record.type, out var type))
                    report.AddError($"{path}.type", $"Unknown equipment type '{Truncate(record.type)}'.");
                else if (type == EquipmentType.Infeed)
                    hasInfeed = true;

                if (!TryParseState(record.state, out _))
                    report.AddError($"{path}.state", "State must be 'open' or 'closed'.");

                ValidateRange(report, $"{path}.voltageKv", record.voltageKv, ImportLimits.MinVoltageKv, ImportLimits.MaxVoltageKv);
                ValidateRange(report, $"{path}.x", record.x, -ImportLimits.MaxCoordinateMeters, ImportLimits.MaxCoordinateMeters);
                ValidateRange(report, $"{path}.y", record.y, -ImportLimits.MaxCoordinateMeters, ImportLimits.MaxCoordinateMeters);
                ValidateRange(report, $"{path}.z", record.z, -ImportLimits.MaxCoordinateMeters, ImportLimits.MaxCoordinateMeters);
                ValidateRange(report, $"{path}.rotation", record.rotation, -360f, 360f);
                ValidateRange(report, $"{path}.length", record.length, 0f, ImportLimits.MaxLengthMeters);
                ValidateRange(report, $"{path}.ratedCurrentA", record.ratedCurrentA, 0f, ImportLimits.MaxRatedCurrentAmps);
                ValidateRange(report, $"{path}.ratedPowerMva", record.ratedPowerMva, 0f, ImportLimits.MaxRatedPowerMva);

                if (type == EquipmentType.PowerTransformer && record.ratedPowerMva <= 0f)
                    report.AddError($"{path}.ratedPowerMva", "Power transformers need a rated power above 0.");
                if (type == EquipmentType.Feeder && record.ratedCurrentA <= 0f)
                    report.AddError($"{path}.ratedCurrentA", "Feeders need a rated current above 0.");
            }

            if (!hasInfeed)
                report.AddError("equipment", "At least one Infeed is required to energize the substation.");

            return ids;
        }

        private static void ValidateConnections(ValidationReport report, ConnectionRecord[] connections, HashSet<string> ids)
        {
            if (connections == null)
            {
                report.AddError("connections", "Connections array is required.");
                return;
            }

            if (connections.Length > ImportLimits.MaxConnections)
            {
                report.AddError("connections", $"Too many connections ({connections.Length}). Limit is {ImportLimits.MaxConnections}.");
                return;
            }

            for (var index = 0; index < connections.Length; index++)
            {
                var path = $"connections[{index}]";
                var record = connections[index];
                if (record == null)
                {
                    report.AddError(path, "Entry is null.");
                    continue;
                }

                if (!ids.Contains(record.from ?? string.Empty))
                    report.AddError($"{path}.from", $"Unknown equipment '{Truncate(record.from)}'.");
                if (!ids.Contains(record.to ?? string.Empty))
                    report.AddError($"{path}.to", $"Unknown equipment '{Truncate(record.to)}'.");
                if (record.from != null && record.from == record.to)
                    report.AddError(path, "Equipment cannot connect to itself.");
            }
        }

        private static void ValidateText(ValidationReport report, string path, string value, int maxLength, bool required)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                if (required)
                    report.AddError(path, "Value is required.");
                return;
            }

            if (value.Length > maxLength)
                report.AddError(path, $"Value is longer than {maxLength} characters.");

            foreach (var character in value)
            {
                if (char.IsControl(character))
                {
                    report.AddError(path, "Value contains control characters.");
                    return;
                }
            }
        }

        private static void ValidateRange(ValidationReport report, string path, float value, float min, float max)
        {
            if (float.IsNaN(value) || float.IsInfinity(value) || value < min || value > max)
                report.AddError(path, $"Value must be between {min} and {max}.");
        }

        private static string Truncate(string value)
        {
            if (value == null)
                return "null";

            return value.Length <= 32 ? value : value.Substring(0, 32) + "...";
        }

        #endregion
    }
}
