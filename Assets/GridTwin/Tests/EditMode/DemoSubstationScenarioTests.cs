using System.Linq;
using GridTwin.Domain.Model;
using GridTwin.Domain.Session;
using GridTwin.Domain.Switching;
using GridTwin.Domain.Telemetry;
using GridTwin.Runtime.Core;
using NUnit.Framework;

namespace GridTwin.Tests.EditMode
{
    public sealed class DemoSubstationScenarioTests
    {
        #region State

        private TwinSession session;

        #endregion

        #region Setup

        [SetUp]
        public void SetUp()
        {
            var import = SubstationLoader.LoadFromStreamingAssets("demo_110_20kv.json");
            Assert.That(import.Succeeded, Is.True, import.Report.ToString());
            session = new TwinSession(import.Model, new TwinSessionOptions { TelemetryIntervalSeconds = 1d });
        }

        #endregion

        #region Tests

        [Test]
        public void InitialState_EnergizesAllButEarthingSwitches()
        {
            var earthingSwitches = session.Model.OfType(EquipmentType.EarthingSwitch).Count();

            Assert.That(earthingSwitches, Is.EqualTo(9));
            Assert.That(session.Energization.EnergizedCount, Is.EqualTo(session.Model.Count - earthingSwitches));
        }

        [Test]
        public void LineMaintenance_FollowsSafeIsolationSequence()
        {
            Assert.That(Execute(SwitchCommand.Open("L1_DSB")).Status, Is.EqualTo(SwitchingStatus.Blocked), "Bus disconnector must not break load.");

            Assert.That(Execute(SwitchCommand.Open("L1_CB")).Succeeded, Is.True);
            Assert.That(Execute(SwitchCommand.Open("L1_DSB")).Succeeded, Is.True);
            Assert.That(Execute(SwitchCommand.Open("L1_DSL")).Succeeded, Is.True);
            Assert.That(Execute(SwitchCommand.Close("L1_ES2")).Succeeded, Is.True, "Breaker section is isolated and dead.");

            Assert.That(Execute(SwitchCommand.Close("L1_ES1")).Status, Is.EqualTo(SwitchingStatus.Blocked), "Line is still live from the remote end.");
            session.Switching.SetSourceAvailable("L1_IN", false);
            Assert.That(Execute(SwitchCommand.Close("L1_ES1")).Succeeded, Is.True);

            Assert.That(session.Energization.IsEnergized("BB110"), Is.True, "Line East keeps the 110 kV busbar energized.");
            Assert.That(session.Energization.IsEnergized("F2"), Is.True);
            Assert.That(session.Energization.HasEarthFault(), Is.False);
        }

        [Test]
        public void LosingBothLines_BlacksOutTheSubstation()
        {
            session.Switching.SetSourceAvailable("L1_IN", false);
            session.Switching.SetSourceAvailable("L2_IN", false);

            Assert.That(session.Energization.EnergizedCount, Is.Zero);
        }

        [Test]
        public void TransformerOutage_ShiftsLoadToRemainingTransformer()
        {
            var before = session.ProduceFrame().GetOrDefault("T2", Quantity.LoadingPercent);

            Assert.That(Execute(SwitchCommand.Open("T1_CBLV")).Succeeded, Is.True);
            Assert.That(Execute(SwitchCommand.Open("T1_CB")).Succeeded, Is.True);
            var after = session.ProduceFrame().GetOrDefault("T2", Quantity.LoadingPercent);

            Assert.That(session.Energization.IsEnergized("T1"), Is.False);
            Assert.That(session.Energization.IsEnergized("F1"), Is.True);
            Assert.That(after, Is.EqualTo(before * 2d).Within(before * 0.1d));
        }

        [Test]
        public void FeederOverload_IsTrippedByProtection()
        {
            Assert.That(session.InjectDefaultFault("F3"), Is.True);

            session.Tick(5d);

            Assert.That(session.Model.Get("F3_CB").SwitchState, Is.EqualTo(SwitchState.Open));
            Assert.That(session.Energization.IsEnergized("F3"), Is.False);
            Assert.That(session.Energization.IsEnergized("F2"), Is.True);
            Assert.That(session.Switching.Log.Any(entry => entry.Origin == CommandOrigin.Protection && entry.EquipmentId == "F3_CB"), Is.True);
        }

        [Test]
        public void TransformerCoolingFailure_RaisesAlarm_ThenTripsBothSides()
        {
            Assert.That(session.InjectDefaultFault("T2"), Is.True);

            var sawWarning = false;
            for (var second = 0; second < 400 && session.Model.Get("T2_CB").SwitchState == SwitchState.Closed; second++)
            {
                session.Tick(1d);
                sawWarning |= session.Alarms.SeverityOf("T2") != Domain.Alarms.AlarmSeverity.None;
            }

            Assert.That(sawWarning, Is.True);
            Assert.That(session.Model.Get("T2_CB").SwitchState, Is.EqualTo(SwitchState.Open));
            Assert.That(session.Model.Get("T2_CBLV").SwitchState, Is.EqualTo(SwitchState.Open));
            Assert.That(session.Energization.IsEnergized("F1"), Is.True, "T1 keeps the 20 kV busbar alive.");
        }

        [Test]
        public void Tick_ProducesFramesAtTheConfiguredInterval()
        {
            Assert.That(session.Tick(0.4d), Is.Zero);
            Assert.That(session.Tick(0.7d), Is.EqualTo(1));
            Assert.That(session.Tick(3d), Is.EqualTo(3));
        }

        [Test]
        public void Reset_RestoresTheInitialState()
        {
            session.InjectDefaultFault("F1");
            session.Tick(5d);
            Execute(SwitchCommand.Open("T1_CBLV"));

            session.Reset();

            Assert.That(session.Model.Get("F1_CB").SwitchState, Is.EqualTo(SwitchState.Closed));
            Assert.That(session.Model.Get("T1_CBLV").SwitchState, Is.EqualTo(SwitchState.Closed));
            Assert.That(session.Alarms.ActiveCount, Is.Zero);
            Assert.That(session.LatestFrame.GetOrDefault("F1", Quantity.LoadingPercent), Is.LessThan(100d));
        }

        #endregion

        #region Helpers

        private SwitchingResult Execute(SwitchCommand command)
        {
            return session.Switching.Execute(command);
        }

        #endregion
    }
}
