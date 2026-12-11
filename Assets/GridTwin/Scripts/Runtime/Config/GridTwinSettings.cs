using System.Collections.Generic;
using GridTwin.Domain.Alarms;
using GridTwin.Domain.Model;
using GridTwin.Domain.Protection;
using GridTwin.Domain.Session;
using GridTwin.Domain.Telemetry;
using UnityEngine;

namespace GridTwin.Runtime.Config
{
    [CreateAssetMenu(menuName = "GridTwin/Settings", fileName = "GridTwinSettings")]
    public sealed class GridTwinSettings : ScriptableObject
    {
        #region Inspector

        [Header("Data")]
        [Tooltip("Substation file inside StreamingAssets/Substations. Plain file name only.")]
        [SerializeField] private string substationFile = "demo_110_20kv.json";

        [Header("Simulation")]
        [Tooltip("Seconds between telemetry frames.")]
        [SerializeField, Min(0.05f)] private float telemetryIntervalSeconds = 0.5f;
        [Tooltip("Seed for the simulated SCADA noise. Same seed gives the same values.")]
        [SerializeField] private int seed = 1337;
        [Tooltip("Ambient air temperature in degrees Celsius.")]
        [SerializeField] private float ambientTemperatureCelsius = 20f;
        [Tooltip("Average feeder load as a fraction of rated current.")]
        [SerializeField, Range(0f, 1.5f)] private float baseLoadFactor = 0.6f;
        [Tooltip("Load swing over one simulated day as a fraction of rated current.")]
        [SerializeField, Range(0f, 1f)] private float dailyLoadSwing = 0.25f;
        [Tooltip("Real seconds for one simulated day of load.")]
        [SerializeField, Min(10f)] private float dayLengthSeconds = 600f;
        [Tooltip("Transformer oil thermal time constant in seconds.")]
        [SerializeField, Min(1f)] private float thermalTimeConstantSeconds = 40f;
        [Tooltip("Top oil rise above ambient at rated load.")]
        [SerializeField, Min(0f)] private float oilRiseAtRatedLoadCelsius = 45f;
        [Tooltip("Extra oil rise when a cooling failure fault is injected.")]
        [SerializeField, Min(0f)] private float coolingFailureExtraRiseCelsius = 100f;

        [Header("Protection")]
        [Tooltip("Feeder loading in percent that trips the feeder breaker.")]
        [SerializeField, Min(100f)] private float feederTripLoadingPercent = 140f;
        [Tooltip("Transformer oil temperature that trips the transformer breakers.")]
        [SerializeField, Min(60f)] private float transformerTripTemperatureCelsius = 110f;
        [Tooltip("Consecutive telemetry frames above the setting before a trip.")]
        [SerializeField, Min(1)] private int tripDelayFrames = 3;

        [Header("Alarms")]
        [Tooltip("Transformer oil temperature warning level.")]
        [SerializeField] private float transformerTemperatureWarning = 85f;
        [Tooltip("Transformer oil temperature critical level.")]
        [SerializeField] private float transformerTemperatureCritical = 100f;
        [Tooltip("Loading warning level in percent for transformers and feeders.")]
        [SerializeField] private float loadingWarningPercent = 100f;
        [Tooltip("Loading critical level in percent for transformers and feeders.")]
        [SerializeField] private float loadingCriticalPercent = 120f;
        [Tooltip("Value must drop this far below a level before the alarm clears.")]
        [SerializeField, Min(0f)] private float alarmHysteresis = 3f;

        [Header("XR")]
        [Tooltip("Command line argument that starts the XR Interaction Simulator without a headset.")]
        [SerializeField] private string xrSimulatorArgument = "-xrsim";
        [Tooltip("Start with the XR Interaction Simulator even without the command line argument.")]
        [SerializeField] private bool forceXrSimulator;

        #endregion

        #region Public API

        public string SubstationFile => substationFile;
        public string XrSimulatorArgument => xrSimulatorArgument;
        public bool ForceXrSimulator => forceXrSimulator;

        public TwinSessionOptions ToSessionOptions()
        {
            return new TwinSessionOptions
            {
                TelemetryIntervalSeconds = telemetryIntervalSeconds,
                Seed = seed,
                Simulation = new SimulationProfile
                {
                    AmbientTemperatureCelsius = ambientTemperatureCelsius,
                    BaseLoadFactor = baseLoadFactor,
                    DailyLoadSwing = dailyLoadSwing,
                    DayLengthSeconds = dayLengthSeconds,
                    ThermalTimeConstantSeconds = thermalTimeConstantSeconds,
                    OilRiseAtRatedLoadCelsius = oilRiseAtRatedLoadCelsius,
                    CoolingFailureExtraRiseCelsius = coolingFailureExtraRiseCelsius
                },
                Protection = new ProtectionSettings
                {
                    FeederTripLoadingPercent = feederTripLoadingPercent,
                    TransformerTripTemperatureCelsius = transformerTripTemperatureCelsius,
                    TripDelayFrames = tripDelayFrames
                },
                AlarmThresholds = CreateThresholds()
            };
        }

        #endregion

        #region Private Methods

        private IReadOnlyList<AlarmThreshold> CreateThresholds()
        {
            return new[]
            {
                new AlarmThreshold(Quantity.TemperatureCelsius, EquipmentType.PowerTransformer, transformerTemperatureWarning, transformerTemperatureCritical, alarmHysteresis),
                new AlarmThreshold(Quantity.LoadingPercent, EquipmentType.PowerTransformer, loadingWarningPercent, loadingCriticalPercent, alarmHysteresis),
                new AlarmThreshold(Quantity.LoadingPercent, EquipmentType.Feeder, loadingWarningPercent, loadingCriticalPercent, alarmHysteresis)
            };
        }

        #endregion
    }
}
