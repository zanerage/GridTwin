using System;

namespace GridTwin.Domain.Import
{
    [Serializable]
    public sealed class SubstationDocument
    {
        public int schemaVersion;
        public string name;
        public EquipmentRecord[] equipment;
        public ConnectionRecord[] connections;
    }

    [Serializable]
    public sealed class EquipmentRecord
    {
        public string id;
        public string name;
        public string type;
        public string bay;
        public float voltageKv;
        public float x;
        public float y;
        public float z;
        public float rotation;
        public float length;
        public float ratedCurrentA;
        public float ratedPowerMva;
        public string state;
    }

    [Serializable]
    public sealed class ConnectionRecord
    {
        public string from;
        public string to;
    }
}
