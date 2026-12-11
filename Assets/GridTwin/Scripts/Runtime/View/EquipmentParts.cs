using System.Collections.Generic;
using UnityEngine;

namespace GridTwin.Runtime.View
{
    public sealed class EquipmentParts
    {
        #region State

        public List<Renderer> Conductors { get; } = new List<Renderer>();
        public List<Vector3> LocalAnchors { get; } = new List<Vector3>();
        public Renderer Indicator { get; set; }
        public Transform MovingPart { get; set; }
        public Quaternion OpenRotation { get; set; } = Quaternion.identity;
        public Quaternion ClosedRotation { get; set; } = Quaternion.identity;
        public float BusbarHalfLength { get; set; }

        #endregion
    }
}
