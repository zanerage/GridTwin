using UnityEngine;

namespace GridTwin.Runtime.Config
{
    [CreateAssetMenu(menuName = "GridTwin/Equipment Visual Catalog", fileName = "EquipmentVisualCatalog")]
    public sealed class EquipmentVisualCatalog : ScriptableObject
    {
        #region Inspector

        [Header("Structure Materials")]
        [Tooltip("Galvanized steel for posts, frames and gantries.")]
        [SerializeField] private Material steel;
        [Tooltip("Porcelain or composite insulators.")]
        [SerializeField] private Material insulator;
        [Tooltip("Concrete foundations and plinths.")]
        [SerializeField] private Material concrete;
        [Tooltip("Transformer tank and radiators.")]
        [SerializeField] private Material transformerTank;
        [Tooltip("Control cabinets and mechanism boxes.")]
        [SerializeField] private Material cabinet;
        [Tooltip("Gravel yard surface.")]
        [SerializeField] private Material gravel;
        [Tooltip("Fence panels.")]
        [SerializeField] private Material fence;
        [Tooltip("Control building walls.")]
        [SerializeField] private Material building;

        [Header("Conductor Materials")]
        [Tooltip("Base material for every conductor. Colour is set per state at runtime.")]
        [SerializeField] private Material conductor;
        [Tooltip("Material for switch position indicator lamps.")]
        [SerializeField] private Material indicator;

        [Header("State Colours")]
        [Tooltip("Energized conductor at or above the high voltage limit.")]
        [SerializeField] private Color liveHighVoltage = new Color(1f, 0.38f, 0.12f);
        [Tooltip("Energized conductor below the high voltage limit.")]
        [SerializeField] private Color liveMediumVoltage = new Color(0.16f, 0.62f, 1f);
        [Tooltip("De-energized conductor.")]
        [SerializeField] private Color dead = new Color(0.42f, 0.44f, 0.47f);
        [Tooltip("Earthed conductor.")]
        [SerializeField] private Color earthed = new Color(0.32f, 0.85f, 0.25f);
        [Tooltip("Indicator lamp when a switch is closed.")]
        [SerializeField] private Color indicatorClosed = new Color(0.95f, 0.12f, 0.1f);
        [Tooltip("Indicator lamp when a switch is open.")]
        [SerializeField] private Color indicatorOpen = new Color(0.1f, 0.85f, 0.25f);
        [Tooltip("Highlight for the selected equipment.")]
        [SerializeField] private Color selection = new Color(1f, 0.92f, 0.35f);
        [Tooltip("Pulse colour for warning alarms.")]
        [SerializeField] private Color warning = new Color(1f, 0.7f, 0.05f);
        [Tooltip("Pulse colour for critical alarms.")]
        [SerializeField] private Color critical = new Color(1f, 0.05f, 0.05f);

        [Header("Geometry")]
        [Tooltip("Voltage in kV at or above which the high voltage colour and height are used.")]
        [SerializeField] private float highVoltageLimitKv = 60f;
        [Tooltip("Conductor height above ground for high voltage equipment.")]
        [SerializeField] private float highVoltageConductorHeight = 6.5f;
        [Tooltip("Conductor height above ground for medium voltage equipment.")]
        [SerializeField] private float mediumVoltageConductorHeight = 4f;
        [Tooltip("Width of the connection conductors.")]
        [SerializeField] private float conductorWidth = 0.09f;
        [Tooltip("Conductor sag in metres per 10 metres of span.")]
        [SerializeField] private float sagPerTenMeters = 0.12f;
        [Tooltip("Degrees per second for switch blade animation.")]
        [SerializeField] private float switchAnimationSpeed = 120f;
        [Tooltip("Alarm pulses per second.")]
        [SerializeField] private float alarmPulseFrequency = 1.6f;

        #endregion

        #region Public API

        public Material Steel => steel;
        public Material Insulator => insulator;
        public Material Concrete => concrete;
        public Material TransformerTank => transformerTank;
        public Material Cabinet => cabinet;
        public Material Gravel => gravel;
        public Material Fence => fence;
        public Material Building => building;
        public Material Conductor => conductor;
        public Material Indicator => indicator;
        public Color Dead => dead;
        public Color Earthed => earthed;
        public Color IndicatorClosed => indicatorClosed;
        public Color IndicatorOpen => indicatorOpen;
        public Color Selection => selection;
        public Color Warning => warning;
        public Color Critical => critical;
        public float ConductorWidth => conductorWidth;
        public float SagPerTenMeters => sagPerTenMeters;
        public float SwitchAnimationSpeed => switchAnimationSpeed;
        public float AlarmPulseFrequency => alarmPulseFrequency;

        public bool IsHighVoltage(float voltageKv)
        {
            return voltageKv >= highVoltageLimitKv;
        }

        public Color LiveColor(float voltageKv)
        {
            return IsHighVoltage(voltageKv) ? liveHighVoltage : liveMediumVoltage;
        }

        public float ConductorHeight(float voltageKv)
        {
            return IsHighVoltage(voltageKv) ? highVoltageConductorHeight : mediumVoltageConductorHeight;
        }

        public void Configure(
            Material steelMaterial,
            Material insulatorMaterial,
            Material concreteMaterial,
            Material tankMaterial,
            Material cabinetMaterial,
            Material gravelMaterial,
            Material fenceMaterial,
            Material buildingMaterial,
            Material conductorMaterial,
            Material indicatorMaterial)
        {
            steel = steelMaterial;
            insulator = insulatorMaterial;
            concrete = concreteMaterial;
            transformerTank = tankMaterial;
            cabinet = cabinetMaterial;
            gravel = gravelMaterial;
            fence = fenceMaterial;
            building = buildingMaterial;
            conductor = conductorMaterial;
            indicator = indicatorMaterial;
        }

        #endregion
    }
}
