using GridTwin.Domain.Model;
using GridTwin.Runtime.Config;
using UnityEngine;

namespace GridTwin.Runtime.View
{
    public sealed class EquipmentModelFactory
    {
        #region State

        private readonly EquipmentVisualCatalog catalog;

        #endregion

        #region Construction

        public EquipmentModelFactory(EquipmentVisualCatalog catalog)
        {
            this.catalog = catalog;
        }

        #endregion

        #region Public API

        public EquipmentView Create(Equipment equipment, Transform parent)
        {
            var root = new GameObject($"{equipment.Type} {equipment.Id}");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = new Vector3(equipment.Position.X, equipment.Position.Y, equipment.Position.Z);
            root.transform.localRotation = Quaternion.Euler(0f, equipment.RotationDegrees, 0f);

            var parts = new EquipmentParts();
            var height = catalog.ConductorHeight(equipment.VoltageKv);
            var transform = root.transform;

            switch (equipment.Type)
            {
                case EquipmentType.Infeed: BuildInfeed(transform, parts, height); break;
                case EquipmentType.Busbar: BuildBusbar(transform, parts, height, equipment.LengthMeters); break;
                case EquipmentType.CircuitBreaker: BuildCircuitBreaker(transform, parts, height, equipment.VoltageKv); break;
                case EquipmentType.Disconnector: BuildDisconnector(transform, parts, height); break;
                case EquipmentType.EarthingSwitch: BuildEarthingSwitch(transform, parts, height); break;
                case EquipmentType.PowerTransformer: BuildTransformer(transform, parts, height); break;
                case EquipmentType.CurrentTransformer: BuildInstrumentTransformer(transform, parts, height, false); break;
                case EquipmentType.VoltageTransformer: BuildInstrumentTransformer(transform, parts, height, true); break;
                case EquipmentType.SurgeArrester: BuildSurgeArrester(transform, parts, height); break;
                case EquipmentType.Feeder: BuildFeeder(transform, parts, height); break;
            }

            PartBuilder.FitCollider(root, 0.3f);
            if (equipment.Type == EquipmentType.Infeed)
                BuildOverheadLine(transform, parts, height);

            var view = root.AddComponent<EquipmentView>();
            view.Initialize(equipment, catalog, parts);
            return view;
        }

        #endregion

        #region Builders

        private void BuildInfeed(Transform root, EquipmentParts parts, float height)
        {
            var top = height + 5f;
            Foundation(root, new Vector3(-3f, 0f, 0f), 1.2f);
            Foundation(root, new Vector3(3f, 0f, 0f), 1.2f);
            PartBuilder.Box("Gantry Post L", root, new Vector3(-3f, top * 0.5f, 0f), new Vector3(0.45f, top, 0.45f), catalog.Steel);
            PartBuilder.Box("Gantry Post R", root, new Vector3(3f, top * 0.5f, 0f), new Vector3(0.45f, top, 0.45f), catalog.Steel);
            PartBuilder.Box("Gantry Beam", root, new Vector3(0f, top, 0f), new Vector3(6.9f, 0.5f, 0.5f), catalog.Steel);
            PartBuilder.Cylinder("Insulator String", root, new Vector3(0f, top - 1.85f, 0f), 0.12f, 1.6f, catalog.Insulator);

            var dropTop = top - 1.85f;
            parts.Conductors.Add(PartBuilder.Cylinder("Drop Conductor", root, new Vector3(0f, height, 0f), 0.06f, dropTop - height, catalog.Conductor));
            parts.LocalAnchors.Add(new Vector3(0f, height, 0f));
        }

        private void BuildOverheadLine(Transform root, EquipmentParts parts, float height)
        {
            var attach = new Vector3(0f, height + 3.15f, 0f);
            var towerZ = 24f;
            var towerHeight = height + 12f;
            var arm = new Vector3(0f, towerHeight - 1.6f, towerZ);
            Foundation(root, new Vector3(0f, 0f, towerZ), 2.2f);
            PartBuilder.Box("Tower Leg L", root, new Vector3(-0.9f, towerHeight * 0.5f, towerZ), new Vector3(0.3f, towerHeight, 0.3f), catalog.Steel);
            PartBuilder.Box("Tower Leg R", root, new Vector3(0.9f, towerHeight * 0.5f, towerZ), new Vector3(0.3f, towerHeight, 0.3f), catalog.Steel);
            for (var level = 1; level <= 4; level++)
                PartBuilder.Box($"Tower Brace {level}", root, new Vector3(0f, towerHeight * level / 4.5f, towerZ), new Vector3(2.1f, 0.18f, 0.18f), catalog.Steel);
            PartBuilder.Box("Tower Crossarm", root, new Vector3(0f, towerHeight - 0.4f, towerZ), new Vector3(7f, 0.35f, 0.35f), catalog.Steel);
            PartBuilder.Cylinder("Tower Insulator", root, arm, 0.12f, 1.2f, catalog.Insulator);
            parts.Conductors.Add(PartBuilder.Beam("Overhead Line Span", root, attach, arm, 0.07f, catalog.Conductor));
            parts.Conductors.Add(PartBuilder.Beam("Overhead Line Out", root, arm, arm + new Vector3(0f, 0f, 60f), 0.07f, catalog.Conductor));
        }

        private void BuildBusbar(Transform root, EquipmentParts parts, float height, float length)
        {
            var span = length > 1f ? length : 20f;
            var half = span * 0.5f;
            parts.BusbarHalfLength = half;
            parts.Conductors.Add(PartBuilder.Beam("Busbar Tube", root, new Vector3(-half, height, 0f), new Vector3(half, height, 0f), 0.18f, catalog.Conductor));

            var supports = Mathf.Max(2, Mathf.CeilToInt(span / 8f) + 1);
            var postHeight = height - 1.8f;
            for (var index = 0; index < supports; index++)
            {
                var x = Mathf.Lerp(-half, half, index / (float)(supports - 1));
                Foundation(root, new Vector3(x, 0f, 0f), 1f);
                PartBuilder.Box($"Support {index}", root, new Vector3(x, postHeight * 0.5f, 0f), new Vector3(0.35f, postHeight, 0.35f), catalog.Steel);
                PartBuilder.Cylinder($"Post Insulator {index}", root, new Vector3(x, postHeight, 0f), 0.14f, 1.7f, catalog.Insulator);
            }

            parts.LocalAnchors.Add(new Vector3(0f, height, 0f));
        }

        private void BuildCircuitBreaker(Transform root, EquipmentParts parts, float height, float voltageKv)
        {
            var support = height - 3f;
            var spacing = catalog.IsHighVoltage(voltageKv) ? 1f : 0.45f;

            PartBuilder.Box("Foundation", root, new Vector3(0f, 0.15f, 0f), new Vector3(spacing * 2f + 1.2f, 0.3f, 1.4f), catalog.Concrete);
            PartBuilder.Box("Frame Post L", root, new Vector3(-spacing, support * 0.5f, 0f), new Vector3(0.25f, support, 0.25f), catalog.Steel);
            PartBuilder.Box("Frame Post R", root, new Vector3(spacing, support * 0.5f, 0f), new Vector3(0.25f, support, 0.25f), catalog.Steel);
            PartBuilder.Box("Pole Beam", root, new Vector3(0f, support, 0f), new Vector3(spacing * 2f + 0.6f, 0.22f, 0.6f), catalog.Steel);

            for (var pole = -1; pole <= 1; pole++)
            {
                var x = pole * spacing;
                PartBuilder.Cylinder($"Pole Insulator {pole + 2}", root, new Vector3(x, support + 0.1f, 0f), 0.16f, 2.2f, catalog.Insulator);
                PartBuilder.Cylinder($"Interrupter {pole + 2}", root, new Vector3(x, support + 2.3f, 0f), 0.21f, 0.55f, catalog.Steel);
            }

            parts.Conductors.Add(PartBuilder.Beam("Terminal Bar", root, new Vector3(-spacing - 0.2f, height, 0f), new Vector3(spacing + 0.2f, height, 0f), 0.09f, catalog.Conductor));
            PartBuilder.Box("Mechanism Cabinet", root, new Vector3(0f, 0.95f, -0.75f), new Vector3(0.9f, 1.3f, 0.5f), catalog.Cabinet);
            parts.Indicator = PartBuilder.Sphere("Position Lamp", root, new Vector3(0f, 1.35f, -1.02f), 0.13f, catalog.Indicator);
            parts.LocalAnchors.Add(new Vector3(0f, height, 0f));
        }

        private void BuildDisconnector(Transform root, EquipmentParts parts, float height)
        {
            const float halfSpan = 1.3f;
            var post = height - 1.9f;

            foreach (var z in new[] { -halfSpan, halfSpan })
            {
                Foundation(root, new Vector3(0f, 0f, z), 0.9f);
                PartBuilder.Box("Post", root, new Vector3(0f, post * 0.5f, z), new Vector3(0.3f, post, 0.3f), catalog.Steel);
                PartBuilder.Cylinder("Insulator", root, new Vector3(0f, post + 0.15f, z), 0.13f, 1.6f, catalog.Insulator);
                parts.Conductors.Add(PartBuilder.Box("Contact", root, new Vector3(0f, height - 0.08f, z), new Vector3(0.28f, 0.16f, 0.28f), catalog.Conductor));
            }

            PartBuilder.Box("Base Beam", root, new Vector3(0f, post, 0f), new Vector3(0.3f, 0.3f, halfSpan * 2f + 0.4f), catalog.Steel);

            var pivot = PartBuilder.Pivot("Blade Pivot", root, new Vector3(0f, height, -halfSpan));
            parts.Conductors.Add(PartBuilder.Box("Blade", pivot, new Vector3(0f, 0f, halfSpan), new Vector3(0.1f, 0.1f, halfSpan * 2f), catalog.Conductor));
            parts.MovingPart = pivot;
            parts.ClosedRotation = Quaternion.identity;
            parts.OpenRotation = Quaternion.Euler(-70f, 0f, 0f);

            PartBuilder.Box("Drive Cabinet", root, new Vector3(0.5f, 1f, -halfSpan), new Vector3(0.45f, 0.7f, 0.3f), catalog.Cabinet);
            parts.Indicator = PartBuilder.Sphere("Position Lamp", root, new Vector3(0.5f, 1.45f, -halfSpan), 0.09f, catalog.Indicator);
            parts.LocalAnchors.Add(new Vector3(0f, height, -halfSpan));
            parts.LocalAnchors.Add(new Vector3(0f, height, halfSpan));
        }

        private void BuildEarthingSwitch(Transform root, EquipmentParts parts, float height)
        {
            var post = height - 1.45f;
            Foundation(root, Vector3.zero, 0.8f);
            PartBuilder.Box("Post", root, new Vector3(0f, post * 0.5f, 0f), new Vector3(0.25f, post, 0.25f), catalog.Steel);
            PartBuilder.Box("Fixed Contact", root, new Vector3(0f, height, 0f), new Vector3(0.2f, 0.12f, 0.2f), catalog.Steel);

            var pivot = PartBuilder.Pivot("Arm Pivot", root, new Vector3(0f, post, 0f));
            parts.Conductors.Add(PartBuilder.Box("Earthing Arm", pivot, new Vector3(0f, 0.68f, 0f), new Vector3(0.08f, 1.36f, 0.08f), catalog.Conductor));
            parts.MovingPart = pivot;
            parts.ClosedRotation = Quaternion.identity;
            parts.OpenRotation = Quaternion.Euler(0f, 0f, 80f);

            PartBuilder.Box("Drive Cabinet", root, new Vector3(0.35f, 0.9f, 0f), new Vector3(0.35f, 0.55f, 0.3f), catalog.Cabinet);
            parts.Indicator = PartBuilder.Sphere("Position Lamp", root, new Vector3(0.35f, 1.25f, 0f), 0.08f, catalog.Indicator);
            parts.LocalAnchors.Add(new Vector3(0f, height, 0f));
        }

        private void BuildTransformer(Transform root, EquipmentParts parts, float highVoltageHeight)
        {
            const float tankTop = 3.6f;
            const float lowVoltageHeight = 4.6f;

            PartBuilder.Box("Plinth", root, new Vector3(0f, 0.2f, 0f), new Vector3(5.6f, 0.4f, 4.6f), catalog.Concrete);
            PartBuilder.Box("Tank", root, new Vector3(0f, 2f, 0f), new Vector3(3.6f, 3.2f, 2.6f), catalog.TransformerTank);

            for (var fin = 0; fin < 5; fin++)
            {
                var z = Mathf.Lerp(-0.95f, 0.95f, fin / 4f);
                PartBuilder.Box($"Radiator L{fin}", root, new Vector3(-2.2f, 2f, z), new Vector3(0.75f, 2.4f, 0.08f), catalog.TransformerTank);
                PartBuilder.Box($"Radiator R{fin}", root, new Vector3(2.2f, 2f, z), new Vector3(0.75f, 2.4f, 0.08f), catalog.TransformerTank);
            }

            PartBuilder.Box("Conservator Support", root, new Vector3(1.2f, tankTop + 0.45f, -1.05f), new Vector3(0.15f, 0.9f, 0.15f), catalog.Steel);
            PartBuilder.Beam("Conservator", root, new Vector3(-0.3f, tankTop + 1.05f, -1.05f), new Vector3(2f, tankTop + 1.05f, -1.05f), 0.8f, catalog.TransformerTank);
            PartBuilder.Box("Control Cabinet", root, new Vector3(-1.2f, 1.2f, -1.6f), new Vector3(1f, 1.4f, 0.5f), catalog.Cabinet);

            for (var phase = -1; phase <= 1; phase++)
            {
                var x = phase * 0.9f;
                PartBuilder.Cylinder($"HV Bushing {phase + 2}", root, new Vector3(x, tankTop, 0.8f), 0.14f, highVoltageHeight - tankTop - 0.1f, catalog.Insulator);
                PartBuilder.Cylinder($"LV Bushing {phase + 2}", root, new Vector3(x * 0.7f, tankTop, -0.4f), 0.11f, lowVoltageHeight - tankTop - 0.1f, catalog.Insulator);
            }

            parts.Conductors.Add(PartBuilder.Beam("HV Terminal Bar", root, new Vector3(-1.1f, highVoltageHeight, 0.8f), new Vector3(1.1f, highVoltageHeight, 0.8f), 0.09f, catalog.Conductor));
            parts.Conductors.Add(PartBuilder.Beam("LV Terminal Bar", root, new Vector3(-0.85f, lowVoltageHeight, -0.4f), new Vector3(0.85f, lowVoltageHeight, -0.4f), 0.09f, catalog.Conductor));
            parts.LocalAnchors.Add(new Vector3(0f, highVoltageHeight, 0.8f));
            parts.LocalAnchors.Add(new Vector3(0f, lowVoltageHeight, -0.4f));
        }

        private void BuildInstrumentTransformer(Transform root, EquipmentParts parts, float height, bool voltageTransformer)
        {
            var headHeight = voltageTransformer ? 0.8f : 0.6f;
            var insulator = 1.8f;
            var post = height - insulator - headHeight;

            Foundation(root, Vector3.zero, 0.9f);
            PartBuilder.Box("Post", root, new Vector3(0f, post * 0.5f, 0f), new Vector3(0.3f, post, 0.3f), catalog.Steel);
            PartBuilder.Cylinder("Insulator", root, new Vector3(0f, post, 0f), voltageTransformer ? 0.2f : 0.17f, insulator, catalog.Insulator);

            if (voltageTransformer)
                PartBuilder.Box("Head", root, new Vector3(0f, post + insulator + headHeight * 0.5f, 0f), new Vector3(0.55f, headHeight, 0.55f), catalog.Cabinet);
            else
                PartBuilder.Cylinder("Head", root, new Vector3(0f, post + insulator, 0f), 0.32f, headHeight, catalog.Cabinet);

            parts.Conductors.Add(PartBuilder.Box("Terminal", root, new Vector3(0f, height, 0f), new Vector3(0.3f, 0.1f, 0.3f), catalog.Conductor));
            parts.LocalAnchors.Add(new Vector3(0f, height, 0f));
        }

        private void BuildSurgeArrester(Transform root, EquipmentParts parts, float height)
        {
            const int discs = 5;
            var post = height - 2.2f;
            Foundation(root, Vector3.zero, 0.8f);
            PartBuilder.Box("Post", root, new Vector3(0f, post * 0.5f, 0f), new Vector3(0.25f, post, 0.25f), catalog.Steel);

            for (var disc = 0; disc < discs; disc++)
                PartBuilder.Cylinder($"Arrester Unit {disc}", root, new Vector3(0f, post + disc * 0.42f, 0f), 0.2f, 0.36f, catalog.Insulator);

            parts.Conductors.Add(PartBuilder.Box("Line Terminal", root, new Vector3(0f, height, 0f), new Vector3(0.22f, 0.12f, 0.22f), catalog.Conductor));
            parts.LocalAnchors.Add(new Vector3(0f, height, 0f));
        }

        private void BuildFeeder(Transform root, EquipmentParts parts, float height)
        {
            var post = height - 1.6f;
            Foundation(root, Vector3.zero, 0.9f);
            PartBuilder.Box("Post", root, new Vector3(0f, post * 0.5f, 0f), new Vector3(0.3f, post, 0.3f), catalog.Steel);
            PartBuilder.Cylinder("Cable Sealing End", root, new Vector3(0f, post, 0f), 0.12f, 1.45f, catalog.Insulator);
            PartBuilder.Cylinder("Cable", root, new Vector3(0.25f, 0f, 0f), 0.07f, post, catalog.Cabinet);
            PartBuilder.Box("Cable Trench", root, new Vector3(0f, 0.08f, -3.2f), new Vector3(0.8f, 0.16f, 5f), catalog.Concrete);
            parts.Conductors.Add(PartBuilder.Box("Terminal", root, new Vector3(0f, height, 0f), new Vector3(0.26f, 0.12f, 0.26f), catalog.Conductor));
            parts.LocalAnchors.Add(new Vector3(0f, height, 0f));
        }

        private void Foundation(Transform root, Vector3 localPosition, float size)
        {
            PartBuilder.Box("Foundation", root, localPosition + new Vector3(0f, 0.12f, 0f), new Vector3(size, 0.24f, size), catalog.Concrete);
        }

        #endregion
    }
}
