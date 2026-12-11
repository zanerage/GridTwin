using GridTwin.Domain.Common;
using GridTwin.Domain.Model;
using GridTwin.Domain.Switching;
using NUnit.Framework;

namespace GridTwin.Tests.EditMode
{
    public sealed class SwitchingServiceTests
    {
        #region Tests

        [Test]
        public void UnknownEquipment_IsRejectedAndLogged()
        {
            var switching = TestModels.Switching(TestModels.Radial());

            var result = switching.Execute(SwitchCommand.Open("NOPE"));

            Assert.That(result.Status, Is.EqualTo(SwitchingStatus.UnknownEquipment));
            Assert.That(switching.Log, Has.Count.EqualTo(1));
        }

        [Test]
        public void NonSwitchingEquipment_IsRejected()
        {
            var switching = TestModels.Switching(TestModels.Radial());

            Assert.That(switching.Execute(SwitchCommand.Open("BUS")).Status, Is.EqualTo(SwitchingStatus.NotASwitchingDevice));
            Assert.That(switching.Trip("L_DS").Status, Is.EqualTo(SwitchingStatus.NotASwitchingDevice));
        }

        [Test]
        public void SameState_ReturnsNoChange()
        {
            var switching = TestModels.Switching(TestModels.Radial());

            Assert.That(switching.Execute(SwitchCommand.Close("L_CB")).Status, Is.EqualTo(SwitchingStatus.NoChange));
        }

        [Test]
        public void Execute_RaisesEventsOnce_AndStampsTime()
        {
            var clock = new ManualClock();
            clock.Set(42d);
            var switching = TestModels.Switching(TestModels.Radial(), clock);
            var commands = 0;
            var recalculations = 0;
            switching.CommandProcessed += _ => commands++;
            switching.EnergizationChanged += _ => recalculations++;

            var result = switching.Execute(SwitchCommand.Open("F_CB"));

            Assert.That(result.Succeeded, Is.True);
            Assert.That(result.TimeSeconds, Is.EqualTo(42d));
            Assert.That(commands, Is.EqualTo(1));
            Assert.That(recalculations, Is.EqualTo(1));
            Assert.That(switching.Energization.IsEnergized("F"), Is.False);
        }

        [Test]
        public void BlockedCommand_DoesNotRecalculate()
        {
            var switching = TestModels.Switching(TestModels.Radial());
            var recalculations = 0;
            switching.EnergizationChanged += _ => recalculations++;

            switching.Execute(SwitchCommand.Open("L_DS"));

            Assert.That(recalculations, Is.Zero);
        }

        [Test]
        public void Toggle_FlipsState()
        {
            var model = TestModels.Radial();
            var switching = TestModels.Switching(model);

            switching.Toggle("F_CB");
            Assert.That(model.Get("F_CB").SwitchState, Is.EqualTo(SwitchState.Open));

            switching.Toggle("F_CB");
            Assert.That(model.Get("F_CB").SwitchState, Is.EqualTo(SwitchState.Closed));
        }

        [Test]
        public void Log_IsCapped()
        {
            var switching = TestModels.Switching(TestModels.Radial());

            for (var index = 0; index < SwitchingService.MaxLogEntries + 50; index++)
                switching.Toggle("F_CB");

            Assert.That(switching.Log, Has.Count.EqualTo(SwitchingService.MaxLogEntries));
        }

        [Test]
        public void Preview_DoesNotChangeState()
        {
            var model = TestModels.Radial();
            var switching = TestModels.Switching(model);

            var verdict = switching.Preview(SwitchCommand.Open("L_DS"));

            Assert.That(verdict.IsBlocked, Is.True);
            Assert.That(model.Get("L_DS").SwitchState, Is.EqualTo(SwitchState.Closed));
            Assert.That(switching.Log, Is.Empty);
        }

        [Test]
        public void Reset_RestoresInitialStates_AndSources()
        {
            var model = TestModels.Radial();
            var switching = TestModels.Switching(model);
            switching.Execute(SwitchCommand.Open("L_CB"));
            switching.SetSourceAvailable("IN", false);

            switching.ResetToInitialState();

            Assert.That(model.Get("L_CB").SwitchState, Is.EqualTo(SwitchState.Closed));
            Assert.That(model.IsSourceAvailable("IN"), Is.True);
            Assert.That(switching.Energization.IsEnergized("F"), Is.True);
            Assert.That(switching.Log, Is.Empty);
        }

        [Test]
        public void ProtectionTrip_BypassesOperatorInterlocks()
        {
            var model = TestModels.Radial();
            var switching = TestModels.Switching(model);

            var result = switching.Trip("L_CB");

            Assert.That(result.Succeeded, Is.True);
            Assert.That(result.Origin, Is.EqualTo(CommandOrigin.Protection));
        }

        #endregion
    }
}
