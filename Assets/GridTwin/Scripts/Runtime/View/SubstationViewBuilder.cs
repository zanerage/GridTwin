using GridTwin.Domain.Model;
using GridTwin.Runtime.Config;
using UnityEngine;

namespace GridTwin.Runtime.View
{
    public sealed class SubstationViewBuilder
    {
        #region Constants

        private const float YardMargin = 12f;
        private const float FenceHeight = 2.4f;
        private const float FencePostSpacing = 4f;

        #endregion

        #region State

        private readonly EquipmentVisualCatalog catalog;
        private readonly EquipmentModelFactory factory;

        #endregion

        #region Construction

        public SubstationViewBuilder(EquipmentVisualCatalog catalog)
        {
            this.catalog = catalog;
            factory = new EquipmentModelFactory(catalog);
        }

        #endregion

        #region Public API

        public SubstationView Build(SubstationModel model, Transform parent)
        {
            var root = new GameObject($"Substation - {model.Name}");
            root.transform.SetParent(parent, false);
            var view = new SubstationView(root);

            var equipmentRoot = new GameObject("Equipment").transform;
            equipmentRoot.SetParent(root.transform, false);
            foreach (var equipment in model.Equipment)
                view.Add(factory.Create(equipment, equipmentRoot));

            var conductorRoot = new GameObject("Conductors").transform;
            conductorRoot.SetParent(root.transform, false);
            foreach (var connection in model.Connections)
            {
                view.TryGet(connection.From, out var from);
                view.TryGet(connection.To, out var to);
                var connectionObject = new GameObject($"Conductor {connection.From}-{connection.To}");
                connectionObject.transform.SetParent(conductorRoot, false);
                var connectionView = connectionObject.AddComponent<ConnectionView>();
                connectionView.Initialize(connection, from, to, catalog);
                view.Add(connectionView);
            }

            BuildSite(model, view);
            return view;
        }

        #endregion

        #region Private Methods

        private void BuildSite(SubstationModel model, SubstationView view)
        {
            var bounds = EquipmentBounds(model);
            bounds.Expand(new Vector3(YardMargin * 2f, 0f, YardMargin * 2f));
            view.YardBounds = bounds;

            var site = new GameObject("Site").transform;
            site.SetParent(view.Root.transform, false);

            var ground = PartBuilder.Box("Yard Gravel", site, new Vector3(bounds.center.x, -0.1f, bounds.center.z), new Vector3(bounds.size.x, 0.2f, bounds.size.z), catalog.Gravel).gameObject;
            ground.AddComponent<BoxCollider>();
            view.Ground = ground;

            var outer = PartBuilder.Box("Surrounding Ground", site, new Vector3(bounds.center.x, -0.25f, bounds.center.z), new Vector3(bounds.size.x + 160f, 0.2f, bounds.size.z + 160f), catalog.Concrete);
            outer.gameObject.name = "Surrounding Ground";

            BuildFence(site, bounds);
            BuildControlBuilding(site, bounds, view);
        }

        private void BuildFence(Transform site, Bounds bounds)
        {
            var fence = new GameObject("Fence").transform;
            fence.SetParent(site, false);
            var min = bounds.min;
            var max = bounds.max;
            var corners = new[]
            {
                new Vector3(min.x, 0f, min.z),
                new Vector3(max.x, 0f, min.z),
                new Vector3(max.x, 0f, max.z),
                new Vector3(min.x, 0f, max.z)
            };

            for (var side = 0; side < 4; side++)
            {
                var from = corners[side];
                var to = corners[(side + 1) % 4];
                var length = Vector3.Distance(from, to);
                var posts = Mathf.Max(2, Mathf.CeilToInt(length / FencePostSpacing) + 1);

                for (var post = 0; post < posts; post++)
                {
                    var point = Vector3.Lerp(from, to, post / (float)(posts - 1));
                    PartBuilder.Box("Fence Post", fence, point + Vector3.up * (FenceHeight * 0.5f), new Vector3(0.12f, FenceHeight, 0.12f), catalog.Steel);
                }

                PartBuilder.Beam("Fence Panel", fence, from + Vector3.up * 1.2f, to + Vector3.up * 1.2f, 0.04f, catalog.Fence).transform.localScale =
                    new Vector3(0.04f, FenceHeight - 0.2f, length);
                PartBuilder.Beam("Fence Top Rail", fence, from + Vector3.up * FenceHeight, to + Vector3.up * FenceHeight, 0.08f, catalog.Steel);
            }
        }

        private void BuildControlBuilding(Transform site, Bounds bounds, SubstationView view)
        {
            var building = new GameObject("Control Building").transform;
            building.SetParent(site, false);
            var origin = new Vector3(bounds.min.x + 9f, 0f, bounds.min.z + 8f);
            building.localPosition = origin;

            PartBuilder.Box("Walls", building, new Vector3(0f, 2.2f, 0f), new Vector3(11f, 4.4f, 7f), catalog.Building);
            PartBuilder.Box("Roof", building, new Vector3(0f, 4.55f, 0f), new Vector3(11.6f, 0.3f, 7.6f), catalog.Steel);
            PartBuilder.Box("Door", building, new Vector3(-3f, 1.1f, 3.52f), new Vector3(1.2f, 2.2f, 0.05f), catalog.Cabinet);

            var anchor = new GameObject("Control Room Panel Anchor").transform;
            anchor.SetParent(building, false);
            anchor.localPosition = new Vector3(2f, 2.4f, 4.6f);
            anchor.localRotation = Quaternion.identity;
            view.ControlRoomAnchor = anchor;
        }

        private static Bounds EquipmentBounds(SubstationModel model)
        {
            var first = true;
            var bounds = new Bounds();
            foreach (var equipment in model.Equipment)
            {
                var halfLength = equipment.Type == EquipmentType.Busbar ? Mathf.Max(equipment.LengthMeters, 1f) * 0.5f : 3f;
                var center = new Vector3(equipment.Position.X, 0f, equipment.Position.Z);
                var extent = new Bounds(center, new Vector3(halfLength * 2f, 0f, 6f));
                if (first)
                {
                    bounds = extent;
                    first = false;
                }
                else
                {
                    bounds.Encapsulate(extent);
                }
            }

            return bounds;
        }

        #endregion
    }
}
