using System;
using System.Collections.Generic;
using System.Linq;
using GridTwin.Domain.Model;
using GridTwin.Domain.Switching;
using GridTwin.Domain.Telemetry;

namespace GridTwin.Domain.Protection
{
    public sealed class ProtectionSettings
    {
        #region State

        public double FeederTripLoadingPercent { get; set; } = 140d;
        public double TransformerTripTemperatureCelsius { get; set; } = 110d;
        public int TripDelayFrames { get; set; } = 3;

        public static ProtectionSettings Default => new ProtectionSettings();

        #endregion
    }

    public readonly struct ProtectionTrip
    {
        #region State

        public string ProtectedEquipmentId { get; }
        public string BreakerId { get; }
        public string Reason { get; }
        public double TimeSeconds { get; }

        #endregion

        #region Construction

        public ProtectionTrip(string protectedEquipmentId, string breakerId, string reason, double timeSeconds)
        {
            ProtectedEquipmentId = protectedEquipmentId;
            BreakerId = breakerId;
            Reason = reason;
            TimeSeconds = timeSeconds;
        }

        #endregion
    }

    public sealed class ProtectionRelay
    {
        #region Events

        public event Action<ProtectionTrip> Tripped;

        #endregion

        #region State

        private readonly SubstationModel model;
        private readonly SwitchingService switching;
        private readonly ProtectionSettings settings;
        private readonly Dictionary<string, int> pickupCounters = new Dictionary<string, int>(StringComparer.Ordinal);

        public bool Enabled { get; set; } = true;

        #endregion

        #region Construction

        public ProtectionRelay(SubstationModel model, SwitchingService switching, ProtectionSettings settings = null)
        {
            this.model = model ?? throw new ArgumentNullException(nameof(model));
            this.switching = switching ?? throw new ArgumentNullException(nameof(switching));
            this.settings = settings ?? ProtectionSettings.Default;
        }

        #endregion

        #region Public API

        public IReadOnlyList<ProtectionTrip> Evaluate(TelemetryFrame frame)
        {
            if (frame == null)
                throw new ArgumentNullException(nameof(frame));

            var trips = new List<ProtectionTrip>();
            if (!Enabled)
                return trips;

            foreach (var feeder in model.OfType(EquipmentType.Feeder))
            {
                var loading = frame.GetOrDefault(feeder.Id, Quantity.LoadingPercent);
                if (PickedUp(feeder.Id, loading >= settings.FeederTripLoadingPercent))
                    TripBay(feeder, $"Overcurrent {loading:0}% on {feeder.Name}", frame.TimeSeconds, trips);
            }

            foreach (var transformer in model.OfType(EquipmentType.PowerTransformer))
            {
                var temperature = frame.GetOrDefault(transformer.Id, Quantity.TemperatureCelsius);
                if (PickedUp(transformer.Id, temperature >= settings.TransformerTripTemperatureCelsius))
                    TripBay(transformer, $"Oil temperature {temperature:0} °C on {transformer.Name}", frame.TimeSeconds, trips);
            }

            foreach (var trip in trips)
                Tripped?.Invoke(trip);

            return trips;
        }

        public void Reset()
        {
            pickupCounters.Clear();
        }

        #endregion

        #region Private Methods

        private bool PickedUp(string equipmentId, bool aboveSetting)
        {
            if (!aboveSetting)
            {
                pickupCounters.Remove(equipmentId);
                return false;
            }

            pickupCounters.TryGetValue(equipmentId, out var count);
            count++;
            pickupCounters[equipmentId] = count;
            if (count < Math.Max(1, settings.TripDelayFrames))
                return false;

            pickupCounters.Remove(equipmentId);
            return true;
        }

        private void TripBay(Equipment protectedEquipment, string reason, double timeSeconds, List<ProtectionTrip> trips)
        {
            var breakers = InterlockQueries.RelatedDevices(model, protectedEquipment, EquipmentType.CircuitBreaker)
                .Where(breaker => breaker.SwitchState == SwitchState.Closed)
                .ToList();

            foreach (var breaker in breakers)
            {
                var result = switching.Trip(breaker.Id);
                if (result.Succeeded)
                    trips.Add(new ProtectionTrip(protectedEquipment.Id, breaker.Id, reason, timeSeconds));
            }
        }

        #endregion
    }
}
