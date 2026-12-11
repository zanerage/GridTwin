using GridTwin.Domain.Model;
using GridTwin.Runtime.Config;
using UnityEngine;

namespace GridTwin.Runtime.View
{
    [RequireComponent(typeof(LineRenderer))]
    public sealed class ConnectionView : MonoBehaviour
    {
        #region Constants

        private const int Segments = 12;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        #endregion

        #region State

        private LineRenderer line;
        private EquipmentVisualCatalog catalog;
        private MaterialPropertyBlock block;
        private float voltageKv;

        public Connection Connection { get; private set; }
        public EquipmentView From { get; private set; }
        public EquipmentView To { get; private set; }
        public ConductorState State { get; private set; } = ConductorState.Dead;

        #endregion

        #region Public API

        public void Initialize(Connection connection, EquipmentView from, EquipmentView to, EquipmentVisualCatalog visualCatalog)
        {
            Connection = connection;
            From = from;
            To = to;
            catalog = visualCatalog;
            voltageKv = Mathf.Min(from.Equipment.VoltageKv, to.Equipment.VoltageKv);
            block = new MaterialPropertyBlock();

            line = GetComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = Segments + 1;
            line.widthMultiplier = catalog.ConductorWidth;
            line.numCapVertices = 2;
            line.generateLightingData = true;
            line.sharedMaterial = catalog.Conductor;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            RebuildGeometry();
            ApplyColor();
        }

        public void RebuildGeometry()
        {
            var start = From.AnchorFor(To.PrimaryAnchor());
            var end = To.AnchorFor(start);
            var span = Vector3.Distance(start, end);
            var sag = span / 10f * catalog.SagPerTenMeters;

            for (var index = 0; index <= Segments; index++)
            {
                var t = index / (float)Segments;
                var point = Vector3.Lerp(start, end, t);
                point.y -= sag * 4f * t * (1f - t);
                line.SetPosition(index, point);
            }
        }

        public void SetState(ConductorState state)
        {
            if (State == state)
                return;

            State = state;
            ApplyColor();
        }

        #endregion

        #region Private Methods

        private void ApplyColor()
        {
            var color = State == ConductorState.Live
                ? catalog.LiveColor(voltageKv)
                : State == ConductorState.Earthed ? catalog.Earthed : catalog.Dead;

            block.Clear();
            block.SetColor(BaseColorId, color);
            block.SetColor(EmissionColorId, State == ConductorState.Live ? color * 0.8f : Color.black);
            line.SetPropertyBlock(block);
        }

        #endregion
    }
}
