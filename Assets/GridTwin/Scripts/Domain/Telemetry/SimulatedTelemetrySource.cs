using System;
using System.Collections.Generic;
using System.Linq;
using GridTwin.Domain.Model;
using GridTwin.Domain.Topology;

namespace GridTwin.Domain.Telemetry
{
    public enum FaultKind
    {
        FeederOverload,
        TransformerCoolingFailure
    }

    public sealed class SimulatedTelemetrySource : ITelemetrySource
    {
        #region Constants

        private const double Sqrt3 = 1.7320508075688772d;

        #endregion

        #region State

        private readonly SubstationModel model;
        private readonly SimulationProfile profile;
        private readonly int seed;
        private readonly Dictionary<string, double> oilTemperatures = new Dictionary<string, double>(StringComparer.Ordinal);
        private readonly Dictionary<string, double> feederPhases = new Dictionary<string, double>(StringComparer.Ordinal);
        private readonly HashSet<(string, FaultKind)> faults = new HashSet<(string, FaultKind)>();
        private Random random;
        private double lastTimeSeconds = double.NaN;

        public string DisplayName => "Simulated SCADA";
        public IEnumerable<(string EquipmentId, FaultKind Kind)> ActiveFaults => faults;

        #endregion

        #region Construction

        public SimulatedTelemetrySource(SubstationModel model, SimulationProfile profile = null, int seed = 1337)
        {
            this.model = model ?? throw new ArgumentNullException(nameof(model));
            this.profile = profile ?? SimulationProfile.Default;
            this.seed = seed;
            Reset();
        }

        #endregion

        #region Public API

        public bool InjectFault(string equipmentId, FaultKind kind)
        {
            if (!model.TryGet(equipmentId, out var equipment))
                return false;

            var valid = (kind == FaultKind.FeederOverload && equipment.Type == EquipmentType.Feeder)
                || (kind == FaultKind.TransformerCoolingFailure && equipment.Type == EquipmentType.PowerTransformer);

            return valid && faults.Add((equipmentId, kind));
        }

        public bool HasFault(string equipmentId)
        {
            return faults.Any(fault => fault.Item1 == equipmentId);
        }

        public void ClearFaults()
        {
            faults.Clear();
        }

        public void Reset()
        {
            random = new Random(seed);
            faults.Clear();
            lastTimeSeconds = double.NaN;
            oilTemperatures.Clear();
            feederPhases.Clear();

            var index = 0;
            foreach (var feeder in model.OfType(EquipmentType.Feeder))
                feederPhases[feeder.Id] = index++ * 0.9d;
        }

        public TelemetryFrame Next(double timeSeconds, EnergizationResult energization)
        {
            if (energization == null)
                throw new ArgumentNullException(nameof(energization));

            var deltaSeconds = double.IsNaN(lastTimeSeconds) ? 0d : Math.Max(0d, timeSeconds - lastTimeSeconds);
            lastTimeSeconds = timeSeconds;

            var samples = new List<TelemetrySample>();
            var feederCurrents = ComputeFeederCurrents(timeSeconds, energization);
            var lowVoltagePowerMva = feederCurrents.Sum(pair => ApparentPowerMva(model.Get(pair.Key).VoltageKv, pair.Value));

            var liveTransformers = model.OfType(EquipmentType.PowerTransformer).Where(t => energization.IsEnergized(t.Id)).ToList();
            var transformerShareMva = liveTransformers.Count > 0 ? lowVoltagePowerMva / liveTransformers.Count : 0d;

            var liveInfeeds = model.OfType(EquipmentType.Infeed).Where(i => energization.IsEnergized(i.Id) && model.IsSourceAvailable(i.Id)).ToList();
            var highVoltagePowerMva = transformerShareMva * liveTransformers.Count;
            var infeedShareMva = liveInfeeds.Count > 0 ? highVoltagePowerMva / liveInfeeds.Count : 0d;

            var averageLoad = ComputeAverageLoadFactor(timeSeconds);
            var bayPower = new Dictionary<string, double>(StringComparer.Ordinal);

            foreach (var feeder in model.OfType(EquipmentType.Feeder))
            {
                var current = feederCurrents.TryGetValue(feeder.Id, out var value) ? value : 0d;
                samples.Add(new TelemetrySample(feeder.Id, Quantity.CurrentAmps, current));
                samples.Add(new TelemetrySample(feeder.Id, Quantity.LoadingPercent, Percent(current, feeder.RatedCurrentAmps)));
                AddBayPower(bayPower, feeder.Bay, ApparentPowerMva(feeder.VoltageKv, current));
            }

            foreach (var transformer in model.OfType(EquipmentType.PowerTransformer))
            {
                var live = energization.IsEnergized(transformer.Id);
                var powerMva = live ? transformerShareMva : 0d;
                var loading = Percent(powerMva, transformer.RatedPowerMva);
                var temperature = UpdateOilTemperature(transformer.Id, loading, deltaSeconds);

                samples.Add(new TelemetrySample(transformer.Id, Quantity.LoadingPercent, loading));
                samples.Add(new TelemetrySample(transformer.Id, Quantity.TemperatureCelsius, temperature));
                samples.Add(new TelemetrySample(transformer.Id, Quantity.CurrentAmps, CurrentAmps(transformer.VoltageKv, powerMva)));
                AddBayPower(bayPower, transformer.Bay, powerMva);
            }

            foreach (var infeed in model.OfType(EquipmentType.Infeed))
            {
                var powerMva = liveInfeeds.Contains(infeed) ? infeedShareMva : 0d;
                samples.Add(new TelemetrySample(infeed.Id, Quantity.CurrentAmps, CurrentAmps(infeed.VoltageKv, powerMva)));
                samples.Add(new TelemetrySample(infeed.Id, Quantity.VoltageKv, energization.IsEnergized(infeed.Id) ? Voltage(infeed.VoltageKv, averageLoad) : 0d));
                AddBayPower(bayPower, infeed.Bay, powerMva);
            }

            foreach (var equipment in model.Equipment)
            {
                switch (equipment.Type)
                {
                    case EquipmentType.Busbar:
                    case EquipmentType.VoltageTransformer:
                    {
                        var voltage = energization.IsEnergized(equipment.Id) ? Voltage(equipment.VoltageKv, averageLoad) : 0d;
                        samples.Add(new TelemetrySample(equipment.Id, Quantity.VoltageKv, voltage));
                        break;
                    }
                    case EquipmentType.CircuitBreaker:
                    case EquipmentType.Disconnector:
                    case EquipmentType.CurrentTransformer:
                    {
                        var amps = energization.IsEnergized(equipment.Id) && bayPower.TryGetValue(equipment.Bay, out var mva)
                            ? CurrentAmps(equipment.VoltageKv, mva)
                            : 0d;
                        samples.Add(new TelemetrySample(equipment.Id, Quantity.CurrentAmps, amps));
                        break;
                    }
                }
            }

            return new TelemetryFrame(timeSeconds, samples);
        }

        #endregion

        #region Private Methods

        private Dictionary<string, double> ComputeFeederCurrents(double timeSeconds, EnergizationResult energization)
        {
            var currents = new Dictionary<string, double>(StringComparer.Ordinal);
            foreach (var feeder in model.OfType(EquipmentType.Feeder))
            {
                if (!energization.IsEnergized(feeder.Id))
                {
                    currents[feeder.Id] = 0d;
                    continue;
                }

                var phase = feederPhases.TryGetValue(feeder.Id, out var value) ? value : 0d;
                var factor = LoadFactor(timeSeconds, phase) * (1d + Noise());
                if (faults.Contains((feeder.Id, FaultKind.FeederOverload)))
                    factor = Math.Max(factor * profile.OverloadFactor, profile.OverloadMinimumLoadFactor);

                currents[feeder.Id] = Math.Max(0d, factor * feeder.RatedCurrentAmps);
            }

            return currents;
        }

        private double ComputeAverageLoadFactor(double timeSeconds)
        {
            return LoadFactor(timeSeconds, 0d);
        }

        private double LoadFactor(double timeSeconds, double phase)
        {
            var dayLength = profile.DayLengthSeconds > 0d ? profile.DayLengthSeconds : 600d;
            var angle = 2d * Math.PI * timeSeconds / dayLength + phase;
            return profile.BaseLoadFactor + profile.DailyLoadSwing * Math.Sin(angle);
        }

        private double UpdateOilTemperature(string transformerId, double loadingPercent, double deltaSeconds)
        {
            var loadRatio = loadingPercent / 100d;
            var target = profile.AmbientTemperatureCelsius + profile.OilRiseAtRatedLoadCelsius * loadRatio * loadRatio;
            var current = oilTemperatures.TryGetValue(transformerId, out var stored) ? stored : target;
            if (faults.Contains((transformerId, FaultKind.TransformerCoolingFailure)))
                target += profile.CoolingFailureExtraRiseCelsius;

            var tau = Math.Max(0.001d, profile.ThermalTimeConstantSeconds);
            var blend = 1d - Math.Exp(-deltaSeconds / tau);
            current += (target - current) * blend;
            oilTemperatures[transformerId] = current;
            return current;
        }

        private double Voltage(double nominalKv, double loadFactor)
        {
            var drop = profile.VoltageDropAtFullLoad * Clamp01(loadFactor);
            return nominalKv * (1.02d - drop) * (1d + Noise() * 0.2d);
        }

        private double Noise()
        {
            return (random.NextDouble() * 2d - 1d) * profile.NoiseFraction;
        }

        private static void AddBayPower(Dictionary<string, double> bayPower, string bay, double powerMva)
        {
            if (string.IsNullOrEmpty(bay))
                return;

            bayPower[bay] = bayPower.TryGetValue(bay, out var existing) ? Math.Max(existing, powerMva) : powerMva;
        }

        private static double ApparentPowerMva(double voltageKv, double currentAmps)
        {
            return Sqrt3 * voltageKv * currentAmps / 1000d;
        }

        private static double CurrentAmps(double voltageKv, double powerMva)
        {
            return voltageKv <= 0d ? 0d : powerMva * 1000d / (Sqrt3 * voltageKv);
        }

        private static double Percent(double value, double rated)
        {
            return rated <= 0d ? 0d : value / rated * 100d;
        }

        private static double Clamp01(double value)
        {
            return value < 0d ? 0d : value > 1d ? 1d : value;
        }

        #endregion
    }
}
