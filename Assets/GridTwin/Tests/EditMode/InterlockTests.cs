using GridTwin.Domain.Model;
using GridTwin.Domain.Switching;
using NUnit.Framework;

namespace GridTwin.Tests.EditMode
{
    public sealed class InterlockTests
    {
        #region Tests

        [Test]
        public void Disconnector_IsBlocked_WhileBayBreakerIsClosed()
        {
            var model = TestModels.Radial();
            var switching = TestModels.Switching(model);

            var result = switching.Execute(SwitchCommand.Open("L_DS"));

            Assert.That(result.Status, Is.EqualTo(SwitchingStatus.Blocked));
            Assert.That(result.BlockingRule, Is.EqualTo(new DisconnectorOffLoadRule().Name));
            Assert.That(model.Get("L_DS").SwitchState, Is.EqualTo(SwitchState.Closed));
        }

        [Test]
        public void Disconnector_CanOperate_AfterBreakerIsOpen()
        {
            var model = TestModels.Radial();
            var switching = TestModels.Switching(model);
            switching.Execute(SwitchCommand.Open("L_CB"));

            var result = switching.Execute(SwitchCommand.Open("L_DS"));

            Assert.That(result.Succeeded, Is.True, result.ToString());
        }

        [Test]
        public void EarthingSwitch_IsBlocked_OnLiveConductor()
        {
            var model = TestModels.Radial();
            var switching = TestModels.Switching(model);
            switching.Execute(SwitchCommand.Open("L_CB"));

            var result = switching.Execute(SwitchCommand.Close("L_ES"));

            Assert.That(result.Status, Is.EqualTo(SwitchingStatus.Blocked));
            Assert.That(result.BlockingRule, Is.EqualTo(new EarthingSwitchDeadConductorRule().Name));
        }

        [Test]
        public void EarthingSwitch_CanOpen_Always()
        {
            var model = TestModels.Radial();
            var switching = TestModels.Switching(model);
            switching.Execute(SwitchCommand.Open("L_CB"));
            switching.Execute(SwitchCommand.Open("L_DS"));
            switching.Execute(SwitchCommand.Close("L_ES"));

            var result = switching.Execute(SwitchCommand.Open("L_ES"));

            Assert.That(result.Succeeded, Is.True, result.ToString());
        }

        [Test]
        public void Breaker_CannotClose_OntoClosedEarth()
        {
            var model = TestModels.Radial();
            var switching = TestModels.Switching(model);
            switching.Execute(SwitchCommand.Open("L_CB"));
            switching.Execute(SwitchCommand.Open("L_DS"));
            switching.Execute(SwitchCommand.Close("L_ES"));

            var breaker = switching.Execute(SwitchCommand.Close("L_CB"));
            var disconnector = switching.Execute(SwitchCommand.Close("L_DS"));

            Assert.That(breaker.Status, Is.EqualTo(SwitchingStatus.Blocked));
            Assert.That(breaker.BlockingRule, Is.EqualTo(new CloseOntoEarthRule().Name));
            Assert.That(disconnector.Status, Is.EqualTo(SwitchingStatus.Blocked));
        }

        [Test]
        public void Breaker_CanAlwaysOpen()
        {
            var model = TestModels.Radial();
            var switching = TestModels.Switching(model);

            Assert.That(switching.Execute(SwitchCommand.Open("F_CB")).Succeeded, Is.True);
            Assert.That(switching.Execute(SwitchCommand.Open("L_CB")).Succeeded, Is.True);
        }

        [Test]
        public void RelatedDevices_UsesNeighbours_WhenNoBayIsSet()
        {
            var equipment = new[]
            {
                new Equipment("IN", "IN", EquipmentType.Infeed, string.Empty, 20f, default),
                new Equipment("DS", "DS", EquipmentType.Disconnector, string.Empty, 20f, default),
                new Equipment("CB", "CB", EquipmentType.CircuitBreaker, string.Empty, 20f, default),
                new Equipment("CB2", "CB2", EquipmentType.CircuitBreaker, string.Empty, 20f, default)
            };
            var model = new SubstationModel("No bays", equipment, new[] { new Connection("IN", "DS"), new Connection("DS", "CB") });

            var related = InterlockQueries.RelatedDevices(model, model.Get("DS"), EquipmentType.CircuitBreaker);

            CollectionAssert.AreEquivalent(new[] { model.Get("CB") }, related);
        }

        #endregion
    }
}
