namespace GridTwin.Domain.Import
{
    public static class ImportLimits
    {
        #region Constants

        public const int SupportedSchemaVersion = 1;
        public const long MaxFileBytes = 1024 * 1024;
        public const int MaxEquipment = 2000;
        public const int MaxConnections = 5000;
        public const int MaxIdLength = 64;
        public const int MaxNameLength = 128;
        public const float MaxCoordinateMeters = 5000f;
        public const float MinVoltageKv = 0.4f;
        public const float MaxVoltageKv = 800f;
        public const float MaxLengthMeters = 1000f;
        public const float MaxRatedCurrentAmps = 10000f;
        public const float MaxRatedPowerMva = 2000f;
        public const string FileExtension = ".json";

        #endregion
    }
}
