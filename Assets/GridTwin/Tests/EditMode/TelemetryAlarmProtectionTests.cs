using System.Collections.Generic;
using System.Linq;
using GridTwin.Domain.Alarms;
using GridTwin.Domain.Model;
using GridTwin.Domain.Protection;
using GridTwin.Domain.Switching;
using GridTwin.Domain.Telemetry;
using NUnit.Framework;

namespace GridTwin.Tests.EditMode
{
    public sealed class TelemetryAlarmProtectionTests
    {
        #region Telemetry

        [Test]
        public void SameSeed_ProducesIdenticalFrames()
        {
            var model = TestModels.Radial();
            var switching = TestModels.Switching(model);
            var first = new SimulatedTelemetrySource(model, seed: 7);
            var second = new SimulatedTelemetrySource(model, seed: 7);

            for (var step = 0; step < 5; step++)
            {
                var a = first.Next(step, switching.Energization);
                var b = second.Next(step, switching.Energization);
                CollectionAssert.AreEqual(a.Samples.Select(sample => sample.Value), b.Samples.Select(sample => sample.Value));
            }
        }

        [Test]
        public void DeadFeeder_HasNoCurrent_AndTransformerNoLoad()
        {
            var model = TestModels.Radial();
            var switching = TestModels.Switching(model);
            switching.Execute(SwitchCommand.Open("L_CB"));
            var source = new SimulatedTelemetrySource(model);

            var frame = source.Next(10d, switching.Energization);

            Assert.That(frame.GetOrDefault("F", Quantity.CurrentAmps), Is.Zero);
            Assert.That(frame.GetOrDefault("T", Quantity.LoadingPercent), Is.Zero);
            Assert.That(frame.GetOrDefault("BUS", Quantity.VoltageKv), Is.Zero);
        }

        [Test]
        public void LiveSubstation_ReportsPlausibleValues()
        {
            var model = TestModels.Radial();
            var switching = TestModels.Switching(model);
            var source = new SimulatedTelemetrySource(model);

            var frame = source.Next(0d, switching.Energization);

            Assert.That(frame.GetOrDefault("BUS", Quantity.VoltageKv), Is.InRange(105d, 115d));
            Assert.That(frame.GetOrDefault("F", Quantity.LoadingPercent), Is.InRange(20d, 100d));
            Assert.That(frame.GetOrDefault("L_CB", Quantity.CurrentAmps), Is.GreaterThan(0d));
        }

        [Test]
        public void FeederOverload_PushesLoadingAboveTripLevel()
        {
            var model = TestModels.Radial();
            var switching = TestModels.Switching(model);
            var source = new SimulatedTelemetrySource(model);

            Assert.That(source.InjectFault("F", FaultKind.FeederOverload), Is.True);
            var frame = source.Next(0d, switching.Energization);

            Assert.That(frame.GetOrDefault("F", Quantity.LoadingPercent), Is.GreaterThanOrEqualTo(150d));
        }

        [Test]
        public void CoolingFailure_HeatsTransformerOverTime()
        {
            var model = TestModels.Radial();
            var switching = TestModels.Switching(model);
            var source = new SimulatedTelemetrySource(model);
            source.InjectFault("T", FaultKind.TransformerCoolingFailure);

            TelemetryFrame frame = null;
            for (var time = 0; time <= 300; time += 5)
                frame = source.Next(time, switching.Energization);

            Assert.That(frame.GetOrDefault("T", Quantity.TemperatureCelsius), Is.GreaterThan(90d));
        }

        [Test]
        public void Faults_OnlyApplyToMatchingEquipment()
        {
            var source = new SimulatedTelemetrySource(TestModels.Radial());

            Assert.That(source.InjectFault("T", FaultKind.FeederOverload), Is.False);
            Assert.That(source.InjectFault("F", FaultKind.TransformerCoolingFailure), Is.False);
            Assert.That(source.InjectFault("GHOST", FaultKind.FeederOverload), Is.False);
            Assert.That(source.InjectFault("F", FaultKind.FeederOverload), Is.True);
            Assert.That(source.InjectFault("F", FaultKind.FeederOverload), Is.False);
        }

        #endregion

        #region Alarms

        [TestCase(80d, AlarmSeverity.None, AlarmSeverity.None)]
        [TestCase(85d, AlarmSeverity.None, AlarmSeverity.Warning)]
        [TestCase(100d, AlarmSeverity.Warning, AlarmSeverity.Critical)]
        [TestCase(98d, AlarmSeverity.Critical, AlarmSeverity.Critical)]
        [TestCase(96d, AlarmSeverity.Critical, AlarmSeverity.Warning)]
        [TestCase(83d, AlarmSeverity.Warning, AlarmSeverity.Warning)]
        [TestCase(81d, AlarmSeverity.Warning, AlarmSeverity.None)]
        public void Classify_UsesLevelsAndHysteresis(double value, AlarmSeverity current, AlarmSeverity expected)
        {
            var threshold = new AlarmThreshold(Quantity.TemperatureCelsius, EquipmentType.PowerTransformer, 85d, 100d, 3d);

            Assert.That(AlarmEvaluator.Classify(value, threshold, current), Is.EqualTo(expected));
        }

        [Test]
        public void Evaluator_RaisesEscalatesAndClears()
        {
            var model = TestModels.Radial();
            var evaluator = new AlarmEvaluator(model, DefaultAlarmThresholds.Create());
            var changes = new List<AlarmChangeKind>();
            evaluator.AlarmChanged += change => changes.Add(change.Kind);

            evaluator.Evaluate(Frame(1d, "T", Quantity.TemperatureCelsius, 90d));
            evaluator.Evaluate(Frame(2d, "T", Quantity.TemperatureCelsius, 105d));
            Assert.That(evaluator.SeverityOf("T"), Is.EqualTo(AlarmSeverity.Critical));
            evaluator.Evaluate(Frame(3d, "T", Quantity.TemperatureCelsius, 40d));

            CollectionAssert.AreEqual(new[] { AlarmChangeKind.Raised, AlarmChangeKind.Escalated, AlarmChangeKind.Cleared }, changes);
            Assert.That(evaluator.ActiveCount, Is.Zero);
        }

        [Test]
        public void Evaluator_IgnoresQuantitiesWithoutThreshold()
        {
            var evaluator = new AlarmEvaluator(TestModels.Radial(), DefaultAlarmThresholds.Create());

            var changes = evaluator.Evaluate(Frame(1d, "BUS", Quantity.VoltageKv, 999d));

            Assert.That(changes, Is.Empty);
        }

        #endregion

        #region Protection

        [Test]
        public void Overcurrent_TripsFeederBreaker_AfterDelay()
        {
            var model = TestModels.Radial();
            var switching = TestModels.Switching(model);
            var relay = new ProtectionRelay(model, switching, new ProtectionSettings { FeederTripLoadingPercent = 140d, TripDelayFrames = 3 });
            var trips = new List<ProtectionTrip>();
            relay.Tripped += trips.Add;

            relay.Evaluate(Frame(1d, "F", Quantity.LoadingPercent, 160d));
            relay.Evaluate(Frame(2d, "F", Quantity.LoadingPercent, 160d));
            Assert.That(model.Get("F_CB").SwitchState, Is.EqualTo(SwitchState.Closed));

            relay.Evaluate(Frame(3d, "F", Quantity.LoadingPercent, 160d));

            Assert.That(model.Get("F_CB").SwitchState, Is.EqualTo(SwitchState.Open));
            Assert.That(trips.Single().BreakerId, Is.EqualTo("F_CB"));
            Assert.That(switching.Log.Last().Origin, Is.EqualTo(CommandOrigin.Protection));
        }

        [Test]
        public void ShortExcursion_DoesNotTrip()
        {
            var model = TestModels.Radial();
            var switching = TestModels.Switching(model);
            var relay = new ProtectionRelay(model, switching);

            relay.Evaluate(Frame(1d, "F", Quantity.LoadingPercent, 160d));
            relay.Evaluate(Frame(2d, "F", Quantity.LoadingPercent, 160d));
            relay.Evaluate(Frame(3d, "F", Quantity.LoadingPercent, 60d));
            relay.Evaluate(Frame(4d, "F", Quantity.LoadingPercent, 160d));

            Assert.That(model.Get("F_CB").SwitchState, Is.EqualTo(SwitchState.Closed));
        }

        [Test]
        public void DisabledRelay_NeverTrips()
        {
            var model = TestModels.Radial();
            var switching = TestModels.Switching(model);
            var relay = new ProtectionRelay(model, switching, new ProtectionSettings { TripDelayFrames = 1 }) { Enabled = false };

            relay.Evaluate(Frame(1d, "F", Quantity.LoadingPercent, 500d));

            Assert.That(model.Get("F_CB").SwitchState, Is.EqualTo(SwitchState.Closed));
        }

        #endregion

        #region Helpers

        private static TelemetryFrame Frame(double time, string id, Quantity quantity, double value)
        {
            return new TelemetryFrame(time, new[] { new TelemetrySample(id, quantity, value) });
        }

        #endregion
    }
}
