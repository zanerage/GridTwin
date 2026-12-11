using System;
using System.Collections.Generic;
using GridTwin.Domain.Alarms;
using GridTwin.Domain.Common;
using GridTwin.Domain.Model;
using GridTwin.Domain.Protection;
using GridTwin.Domain.Switching;
using GridTwin.Domain.Telemetry;
using GridTwin.Domain.Topology;

namespace GridTwin.Domain.Session
{
    public sealed class TwinSessionOptions
    {
        #region State

        public double TelemetryIntervalSeconds { get; set; } = 1d;
        public SimulationProfile Simulation { get; set; } = SimulationProfile.Default;
        public ProtectionSettings Protection { get; set; } = ProtectionSettings.Default;
        public IReadOnlyList<AlarmThreshold> AlarmThresholds { get; set; } = DefaultAlarmThresholds.Create();
        public IReadOnlyList<IInterlockRule> InterlockRules { get; set; } = InterlockQueries.DefaultRules();
        public int Seed { get; set; } = 1337;

        #endregion
    }

    public sealed class TwinSession
    {
        #region Events

        public event Action<TelemetryFrame> FrameProduced;

        #endregion

        #region State

        private readonly ManualClock clock = new ManualClock();
        private readonly double telemetryInterval;
        private double accumulator;

        public SubstationModel Model { get; }
        public SwitchingService Switching { get; }
        public ITelemetrySource Telemetry { get; }
        public AlarmEvaluator Alarms { get; }
        public ProtectionRelay Protection { get; }
        public TelemetryFrame LatestFrame { get; private set; }
        public ISimulationClock Clock => clock;

        public EnergizationResult Energization => Switching.Energization;

        #endregion

        #region Construction

        public TwinSession(SubstationModel model, TwinSessionOptions options = null, ITelemetrySource telemetrySource = null)
        {
            Model = model ?? throw new ArgumentNullException(nameof(model));
            options = options ?? new TwinSessionOptions();

            telemetryInterval = Math.Max(0.05d, options.TelemetryIntervalSeconds);
            Switching = new SwitchingService(model, new EnergizationAnalyzer(), options.InterlockRules, clock);
            Telemetry = telemetrySource ?? new SimulatedTelemetrySource(model, options.Simulation, options.Seed);
            Alarms = new AlarmEvaluator(model, options.AlarmThresholds);
            Protection = new ProtectionRelay(model, Switching, options.Protection);
            LatestFrame = new TelemetryFrame(0d, null);
        }

        #endregion

        #region Public API

        public int Tick(double deltaSeconds)
        {
            if (deltaSeconds <= 0d)
                return 0;

            clock.Advance(deltaSeconds);
            accumulator += deltaSeconds;

            var produced = 0;
            while (accumulator >= telemetryInterval)
            {
                accumulator -= telemetryInterval;
                ProduceFrame();
                produced++;
            }

            return produced;
        }

        public TelemetryFrame ProduceFrame()
        {
            var frame = Telemetry.Next(clock.Seconds, Switching.Energization);
            LatestFrame = frame;
            Alarms.Evaluate(frame);
            Protection.Evaluate(frame);
            FrameProduced?.Invoke(frame);
            return frame;
        }

        public bool InjectFault(string equipmentId, FaultKind kind)
        {
            return Telemetry is SimulatedTelemetrySource simulated && simulated.InjectFault(equipmentId, kind);
        }

        public bool InjectDefaultFault(string equipmentId)
        {
            if (!Model.TryGet(equipmentId, out var equipment))
                return false;

            switch (equipment.Type)
            {
                case EquipmentType.Feeder:
                    return InjectFault(equipmentId, FaultKind.FeederOverload);
                case EquipmentType.PowerTransformer:
                    return InjectFault(equipmentId, FaultKind.TransformerCoolingFailure);
                default:
                    return false;
            }
        }

        public void ClearFaults()
        {
            if (Telemetry is SimulatedTelemetrySource simulated)
                simulated.ClearFaults();
        }

        public void Reset()
        {
            if (Telemetry is SimulatedTelemetrySource simulated)
                simulated.Reset();

            Protection.Reset();
            Alarms.Clear();
            Switching.ResetToInitialState();
            accumulator = 0d;
            ProduceFrame();
        }

        #endregion
    }
}
