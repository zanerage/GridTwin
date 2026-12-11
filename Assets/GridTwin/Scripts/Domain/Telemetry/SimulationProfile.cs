namespace GridTwin.Domain.Telemetry
{
    public sealed class SimulationProfile
    {
        #region State

        public double AmbientTemperatureCelsius { get; set; } = 20d;
        public double BaseLoadFactor { get; set; } = 0.6d;
        public double DailyLoadSwing { get; set; } = 0.25d;
        public double DayLengthSeconds { get; set; } = 600d;
        public double NoiseFraction { get; set; } = 0.01d;
        public double ThermalTimeConstantSeconds { get; set; } = 40d;
        public double OilRiseAtRatedLoadCelsius { get; set; } = 45d;
        public double CoolingFailureExtraRiseCelsius { get; set; } = 100d;
        public double OverloadFactor { get; set; } = 2.5d;
        public double OverloadMinimumLoadFactor { get; set; } = 1.5d;
        public double VoltageDropAtFullLoad { get; set; } = 0.04d;

        public static SimulationProfile Default => new SimulationProfile();

        #endregion
    }
}
