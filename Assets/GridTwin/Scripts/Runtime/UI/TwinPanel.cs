using System.Linq;
using System.Text;
using GridTwin.Domain.Alarms;
using GridTwin.Domain.Model;
using GridTwin.Domain.Session;
using GridTwin.Domain.Switching;
using GridTwin.Domain.Telemetry;
using GridTwin.Runtime.Core;
using UnityEngine;
using UnityEngine.UI;

namespace GridTwin.Runtime.UI
{
    public sealed class TwinPanel : MonoBehaviour
    {
        #region Constants

        private const string HelpText =
            "<b>Mouse</b>  LMB select · double-click operate · RMB orbit · MMB pan · wheel zoom\n" +
            "<b>Keys</b>  Space operate · F fault · C clear faults · O line outage · R reset · Z focus · Esc deselect";

        #endregion

        #region Inspector

        [Header("Refresh")]
        [Tooltip("Seconds between text refreshes.")]
        [SerializeField, Min(0.05f)] private float refreshInterval = 0.2f;

        [Header("Lists")]
        [Tooltip("Maximum alarms listed.")]
        [SerializeField, Min(1)] private int maxAlarms = 6;
        [Tooltip("Maximum event log lines listed.")]
        [SerializeField, Min(1)] private int maxLogLines = 6;

        #endregion

        #region State

        private readonly StringBuilder builder = new StringBuilder(512);
        private TwinSession session;
        private SelectionModel selection;
        private TwinCommands commands;
        private Text header;
        private Text details;
        private Text alarms;
        private Text log;
        private Text status;
        private float nextRefresh;

        public string DetailsText => details != null ? details.text : string.Empty;
        public string StatusText => status != null ? status.text : string.Empty;

        #endregion

        #region Unity Callbacks

        private void Update()
        {
            if (session == null || Time.unscaledTime < nextRefresh)
                return;

            nextRefresh = Time.unscaledTime + refreshInterval;
            Refresh();
        }

        private void OnDestroy()
        {
            if (selection != null)
                selection.Changed -= OnSelectionChanged;
            if (commands != null)
                commands.StatusChanged -= OnStatusChanged;
        }

        #endregion

        #region Public API

        public void Build(TwinSession twinSession, SelectionModel selectionModel, TwinCommands twinCommands, int fontSize, bool showHelp)
        {
            session = twinSession;
            selection = selectionModel;
            commands = twinCommands;

            var root = (RectTransform)transform;
            UiFactory.VerticalLayout(root, Mathf.RoundToInt(fontSize * 0.9f), fontSize * 0.45f);

            header = UiFactory.Label("Header", root, Mathf.RoundToInt(fontSize * 1.25f), FontStyle.Bold, Color.white);
            details = UiFactory.Label("Details", root, fontSize, FontStyle.Normal, new Color(0.88f, 0.92f, 0.96f));
            alarms = UiFactory.Label("Alarms", root, fontSize, FontStyle.Normal, Color.white);
            log = UiFactory.Label("Event Log", root, Mathf.RoundToInt(fontSize * 0.9f), FontStyle.Normal, new Color(0.75f, 0.8f, 0.86f));
            status = UiFactory.Label("Status", root, fontSize, FontStyle.Bold, new Color(1f, 0.9f, 0.55f));

            var firstRow = UiFactory.Row("Buttons Primary", root, fontSize * 0.4f);
            UiFactory.Button("Operate", firstRow, "Operate", fontSize, () => commands.OperateSelected());
            UiFactory.Button("Fault", firstRow, "Inject fault", fontSize, () => commands.InjectFaultOnSelected());
            UiFactory.Button("Outage", firstRow, "Line outage", fontSize, () => commands.ToggleSourceOfSelected());

            var secondRow = UiFactory.Row("Buttons Secondary", root, fontSize * 0.4f);
            UiFactory.Button("Clear", secondRow, "Clear faults", fontSize, () => commands.ClearFaults());
            UiFactory.Button("Reset", secondRow, "Reset", fontSize, () => commands.Reset());

            if (showHelp)
            {
                var help = UiFactory.Label("Help", root, Mathf.RoundToInt(fontSize * 0.8f), FontStyle.Normal, new Color(0.7f, 0.75f, 0.8f));
                help.text = HelpText;
            }

            selection.Changed += OnSelectionChanged;
            commands.StatusChanged += OnStatusChanged;
            Refresh();
        }

        public void Refresh()
        {
            if (session == null)
                return;

            header.text = BuildHeader();
            details.text = BuildDetails();
            alarms.text = BuildAlarms();
            log.text = BuildLog();
            status.text = commands.LastStatus;
        }

        #endregion

        #region Event Handlers

        private void OnSelectionChanged(string previous, string current)
        {
            Refresh();
        }

        private void OnStatusChanged(string message)
        {
            if (status != null)
                status.text = message;
        }

        #endregion

        #region Private Methods

        private string BuildHeader()
        {
            var energized = session.Energization.EnergizedCount;
            var critical = session.Alarms.ActiveAlarms.Count(alarm => alarm.Severity == AlarmSeverity.Critical);
            var warnings = session.Alarms.ActiveCount - critical;
            return $"{session.Model.Name}\n<size={Mathf.RoundToInt(header.fontSize * 0.65f)}><color=#9fb3c8>{session.Telemetry.DisplayName} · t = {session.Clock.Seconds:0}s · energized {energized}/{session.Model.Count} · " +
                   $"<color=#ff5a4e>{critical} critical</color> · <color=#ffb84d>{warnings} warning</color></color></size>";
        }

        private string BuildDetails()
        {
            builder.Clear();
            if (!session.Model.TryGet(selection.SelectedId, out var equipment))
                return "<b>No equipment selected</b>\nSelect a breaker, disconnector, earthing switch, transformer, feeder or line.";

            builder.Append("<b>").Append(equipment.Name).Append("</b>  <color=#9fb3c8>").Append(equipment.Id).Append("</color>\n");
            builder.Append(Spaced(equipment.Type.ToString())).Append(" · ").Append(equipment.VoltageKv.ToString("0.#")).Append(" kV");
            if (!string.IsNullOrEmpty(equipment.Bay))
                builder.Append(" · bay ").Append(equipment.Bay);
            builder.Append('\n');

            var energized = session.Energization.IsEnergized(equipment.Id);
            var earthed = session.Energization.IsEarthed(equipment.Id);
            builder.Append(energized ? "<color=#ff8a4d>ENERGIZED</color>" : earthed ? "<color=#6fe06a>EARTHED</color>" : "<color=#9aa3ad>de-energized</color>");

            if (equipment.IsSwitchingDevice)
            {
                var closed = equipment.SwitchState == SwitchState.Closed;
                builder.Append(" · ").Append(closed ? "<color=#ff4d40>CLOSED</color>" : "<color=#3ddc6b>OPEN</color>");

                var target = closed ? SwitchState.Open : SwitchState.Closed;
                var verdict = session.Switching.Preview(new SwitchCommand(equipment.Id, target));
                builder.Append("\n").Append(closed ? "Open" : "Close").Append(": ");
                builder.Append(verdict.IsBlocked ? $"<color=#ff8a80>interlocked</color> - {verdict.Reason}" : "<color=#9be59b>permitted</color>");
            }

            if (equipment.Type == EquipmentType.Infeed && !session.Model.IsSourceAvailable(equipment.Id))
                builder.Append("\n<color=#ffb84d>Remote end switched off</color>");

            AppendTelemetry(equipment);
            return builder.ToString();
        }

        private void AppendTelemetry(Equipment equipment)
        {
            var frame = session.LatestFrame;
            foreach (Quantity quantity in System.Enum.GetValues(typeof(Quantity)))
            {
                if (!frame.TryGet(equipment.Id, quantity, out var value))
                    continue;

                builder.Append('\n').Append(QuantityFormat.Label(quantity)).Append(": <b>").Append(QuantityFormat.Format(quantity, value)).Append("</b>");
            }
        }

        private string BuildAlarms()
        {
            builder.Clear();
            builder.Append("<b>Alarms</b>");
            var active = session.Alarms.ActiveAlarms.Take(maxAlarms).ToList();
            if (active.Count == 0)
            {
                builder.Append("\n<color=#9be59b>No active alarms</color>");
                return builder.ToString();
            }

            foreach (var alarm in active)
            {
                var color = alarm.Severity == AlarmSeverity.Critical ? "#ff5a4e" : "#ffb84d";
                builder.Append("\n<color=").Append(color).Append(">● ").Append(alarm.Message).Append("</color>");
            }

            return builder.ToString();
        }

        private string BuildLog()
        {
            builder.Clear();
            builder.Append("<b>Switching log</b>");
            var entries = session.Switching.Log;
            if (entries.Count == 0)
            {
                builder.Append("\nNo operations yet");
                return builder.ToString();
            }

            for (var index = entries.Count - 1; index >= 0 && index >= entries.Count - maxLogLines; index--)
            {
                var entry = entries[index];
                var color = entry.Status == SwitchingStatus.Executed
                    ? entry.Origin == CommandOrigin.Protection ? "#ff8a80" : "#c8d3de"
                    : "#ffb84d";
                var prefix = entry.Origin == CommandOrigin.Protection ? "TRIP " : string.Empty;
                builder.Append("\n<color=").Append(color).Append(">").Append(entry.TimeSeconds.ToString("0")).Append("s  ")
                    .Append(prefix).Append(entry.Status == SwitchingStatus.Executed ? entry.Message : $"{entry.Status}: {entry.Message}")
                    .Append("</color>");
            }

            return builder.ToString();
        }

        private static string Spaced(string value)
        {
            var spaced = new StringBuilder(value.Length + 4);
            for (var index = 0; index < value.Length; index++)
            {
                if (index > 0 && char.IsUpper(value[index]))
                    spaced.Append(' ');
                spaced.Append(value[index]);
            }

            return spaced.ToString();
        }

        #endregion
    }
}
