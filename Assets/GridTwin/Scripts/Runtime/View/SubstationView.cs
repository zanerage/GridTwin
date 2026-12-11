using System.Collections.Generic;
using UnityEngine;

namespace GridTwin.Runtime.View
{
    public sealed class SubstationView
    {
        #region State

        private readonly Dictionary<string, EquipmentView> equipmentById = new Dictionary<string, EquipmentView>();
        private readonly List<ConnectionView> connections = new List<ConnectionView>();

        public GameObject Root { get; }
        public GameObject Ground { get; set; }
        public Transform ControlRoomAnchor { get; set; }
        public Bounds YardBounds { get; set; }
        public IReadOnlyCollection<EquipmentView> Equipment => equipmentById.Values;
        public IReadOnlyList<ConnectionView> Connections => connections;

        #endregion

        #region Construction

        public SubstationView(GameObject root)
        {
            Root = root;
        }

        #endregion

        #region Public API

        public void Add(EquipmentView view)
        {
            equipmentById[view.Id] = view;
        }

        public void Add(ConnectionView view)
        {
            connections.Add(view);
        }

        public bool TryGet(string id, out EquipmentView view)
        {
            if (id == null)
            {
                view = null;
                return false;
            }

            return equipmentById.TryGetValue(id, out view);
        }

        #endregion
    }
}
