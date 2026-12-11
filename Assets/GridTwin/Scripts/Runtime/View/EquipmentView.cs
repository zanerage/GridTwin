using System.Collections.Generic;
using GridTwin.Domain.Alarms;
using GridTwin.Domain.Model;
using GridTwin.Runtime.Config;
using UnityEngine;

namespace GridTwin.Runtime.View
{
    [DisallowMultipleComponent]
    public sealed class EquipmentView : MonoBehaviour
    {
        #region Constants

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        #endregion

        #region State

        private readonly List<Renderer> renderers = new List<Renderer>();
        private readonly HashSet<Renderer> conductorSet = new HashSet<Renderer>();
        private EquipmentVisualCatalog catalog;
        private EquipmentParts parts;
        private MaterialPropertyBlock block;
        private Quaternion targetRotation;
        private bool selected;
        private bool effectsDirty = true;

        public Equipment Equipment { get; private set; }
        public string Id => Equipment?.Id;
        public ConductorState ConductorState { get; private set; }
        public SwitchState DisplayedSwitchState { get; private set; }
        public AlarmSeverity AlarmSeverity { get; private set; }
        public bool IsSelected => selected;
        public bool IsAnimating => parts?.MovingPart != null && Quaternion.Angle(parts.MovingPart.localRotation, targetRotation) > 0.1f;

        #endregion

        #region Unity Callbacks

        private void Update()
        {
            if (parts == null)
                return;

            AnimateMovingPart(Time.deltaTime);

            if (AlarmSeverity != AlarmSeverity.None || effectsDirty)
            {
                ApplyVisuals();
                effectsDirty = false;
            }
        }

        #endregion

        #region Public API

        public void Initialize(Equipment equipment, EquipmentVisualCatalog visualCatalog, EquipmentParts equipmentParts)
        {
            Equipment = equipment;
            catalog = visualCatalog;
            parts = equipmentParts;
            block = new MaterialPropertyBlock();

            renderers.Clear();
            GetComponentsInChildren(true, renderers);
            conductorSet.Clear();
            foreach (var conductor in parts.Conductors)
                conductorSet.Add(conductor);

            SetSwitchState(equipment.SwitchState, true);
            ApplyVisuals();
        }

        public Vector3 AnchorFor(Vector3 otherWorldPoint)
        {
            if (parts == null || parts.LocalAnchors.Count == 0)
                return transform.position;

            if (parts.BusbarHalfLength > 0f)
            {
                var anchor = parts.LocalAnchors[0];
                var local = transform.InverseTransformPoint(otherWorldPoint);
                var x = Mathf.Clamp(local.x, -parts.BusbarHalfLength, parts.BusbarHalfLength);
                return transform.TransformPoint(new Vector3(x, anchor.y, anchor.z));
            }

            var best = transform.TransformPoint(parts.LocalAnchors[0]);
            var bestDistance = (best - otherWorldPoint).sqrMagnitude;
            for (var index = 1; index < parts.LocalAnchors.Count; index++)
            {
                var candidate = transform.TransformPoint(parts.LocalAnchors[index]);
                var distance = (candidate - otherWorldPoint).sqrMagnitude;
                if (distance < bestDistance)
                {
                    best = candidate;
                    bestDistance = distance;
                }
            }

            return best;
        }

        public Vector3 PrimaryAnchor()
        {
            return parts == null || parts.LocalAnchors.Count == 0 ? transform.position : transform.TransformPoint(parts.LocalAnchors[0]);
        }

        public void SetConductorState(ConductorState state)
        {
            if (ConductorState == state)
                return;

            ConductorState = state;
            effectsDirty = true;
        }

        public void SetSwitchState(SwitchState state, bool instant)
        {
            DisplayedSwitchState = state;
            effectsDirty = true;
            if (parts?.MovingPart == null)
                return;

            targetRotation = state == SwitchState.Closed ? parts.ClosedRotation : parts.OpenRotation;
            if (instant)
                parts.MovingPart.localRotation = targetRotation;
        }

        public void SetSelected(bool isSelected)
        {
            if (selected == isSelected)
                return;

            selected = isSelected;
            effectsDirty = true;
        }

        public void SetAlarm(AlarmSeverity severity)
        {
            if (AlarmSeverity == severity)
                return;

            AlarmSeverity = severity;
            effectsDirty = true;
        }

        public void CompleteAnimation()
        {
            if (parts?.MovingPart != null)
                parts.MovingPart.localRotation = targetRotation;
        }

        #endregion

        #region Private Methods

        private void AnimateMovingPart(float deltaTime)
        {
            if (parts.MovingPart == null)
                return;

            parts.MovingPart.localRotation = Quaternion.RotateTowards(
                parts.MovingPart.localRotation,
                targetRotation,
                catalog.SwitchAnimationSpeed * deltaTime);
        }

        private void ApplyVisuals()
        {
            if (catalog == null || block == null)
                return;

            var overlay = OverlayEmission();
            var conductorColor = ConductorColor();
            var conductorGlow = ConductorState == ConductorState.Live ? conductorColor * 0.6f : Color.black;

            foreach (var target in renderers)
            {
                if (target == null)
                    continue;

                block.Clear();
                if (target == parts.Indicator)
                {
                    var lamp = DisplayedSwitchState == SwitchState.Closed ? catalog.IndicatorClosed : catalog.IndicatorOpen;
                    block.SetColor(BaseColorId, lamp);
                    block.SetColor(EmissionColorId, lamp * 1.5f + overlay);
                }
                else if (conductorSet.Contains(target))
                {
                    block.SetColor(BaseColorId, conductorColor);
                    block.SetColor(EmissionColorId, conductorGlow + overlay);
                }
                else
                {
                    block.SetColor(EmissionColorId, overlay);
                }

                target.SetPropertyBlock(block);
            }
        }

        private Color ConductorColor()
        {
            switch (ConductorState)
            {
                case ConductorState.Live:
                    return catalog.LiveColor(Equipment.VoltageKv);
                case ConductorState.Earthed:
                    return catalog.Earthed;
                default:
                    return catalog.Dead;
            }
        }

        private Color OverlayEmission()
        {
            if (AlarmSeverity != AlarmSeverity.None)
            {
                var pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * catalog.AlarmPulseFrequency * Mathf.PI * 2f);
                var color = AlarmSeverity == AlarmSeverity.Critical ? catalog.Critical : catalog.Warning;
                return color * Mathf.Lerp(0.15f, 0.9f, pulse);
            }

            return selected ? catalog.Selection * 0.45f : Color.black;
        }

        #endregion
    }
}
