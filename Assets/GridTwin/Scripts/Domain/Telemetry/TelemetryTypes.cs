using System;
using System.Collections.Generic;

namespace GridTwin.Domain.Telemetry
{
    public enum Quantity
    {
        VoltageKv,
        CurrentAmps,
        LoadingPercent,
        TemperatureCelsius
    }

    public readonly struct TelemetrySample
    {
        #region State

        public string EquipmentId { get; }
        public Quantity Quantity { get; }
        public double Value { get; }

        #endregion

        #region Construction

        public TelemetrySample(string equipmentId, Quantity quantity, double value)
        {
            EquipmentId = equipmentId;
            Quantity = quantity;
            Value = value;
        }

        #endregion
    }

    public sealed class TelemetryFrame
    {
        #region State

        private readonly Dictionary<(string, Quantity), double> values = new Dictionary<(string, Quantity), double>();
        private readonly List<TelemetrySample> samples = new List<TelemetrySample>();

        public double TimeSeconds { get; }
        public IReadOnlyList<TelemetrySample> Samples => samples;

        #endregion

        #region Construction

        public TelemetryFrame(double timeSeconds, IEnumerable<TelemetrySample> frameSamples)
        {
            TimeSeconds = timeSeconds;
            if (frameSamples == null)
                return;

            foreach (var sample in frameSamples)
            {
                values[(sample.EquipmentId, sample.Quantity)] = sample.Value;
                samples.Add(sample);
            }
        }

        #endregion

        #region Public API

        public bool TryGet(string equipmentId, Quantity quantity, out double value)
        {
            return values.TryGetValue((equipmentId, quantity), out value);
        }

        public double GetOrDefault(string equipmentId, Quantity quantity, double fallback = 0d)
        {
            return TryGet(equipmentId, quantity, out var value) ? value : fallback;
        }

        #endregion
    }

    public static class QuantityFormat
    {
        #region Public API

        public static string Unit(Quantity quantity)
        {
            switch (quantity)
            {
                case Quantity.VoltageKv: return "kV";
                case Quantity.CurrentAmps: return "A";
                case Quantity.LoadingPercent: return "%";
                case Quantity.TemperatureCelsius: return "°C";
                default: throw new ArgumentOutOfRangeException(nameof(quantity), quantity, null);
            }
        }

        public static string Label(Quantity quantity)
        {
            switch (quantity)
            {
                case Quantity.VoltageKv: return "Voltage";
                case Quantity.CurrentAmps: return "Current";
                case Quantity.LoadingPercent: return "Loading";
                case Quantity.TemperatureCelsius: return "Oil temperature";
                default: throw new ArgumentOutOfRangeException(nameof(quantity), quantity, null);
            }
        }

        public static string Format(Quantity quantity, double value)
        {
            var number = quantity == Quantity.VoltageKv ? value.ToString("0.00") : value.ToString("0");
            return $"{number} {Unit(quantity)}";
        }

        #endregion
    }
}
