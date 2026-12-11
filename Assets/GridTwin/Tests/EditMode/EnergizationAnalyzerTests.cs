using System.Linq;
using GridTwin.Domain.Model;
using GridTwin.Domain.Switching;
using GridTwin.Domain.Topology;
using NUnit.Framework;

namespace GridTwin.Tests.EditMode
{
    public sealed class EnergizationAnalyzerTests
    {
        #region Tests

        [Test]
        public void AllClosed_EnergizesEverythingExceptEarthingSwitches()
        {
            var model = TestModels.Radial();

            var result = new EnergizationAnalyzer().Analyze(model);

            var expected = model.Equipment.Where(item => item.Type != EquipmentType.EarthingSwitch).Select(item => item.Id);
            CollectionAssert.AreEquivalent(expected, result.Energized);
            Assert.That(result.IsEnergized("L_ES"), Is.False);
            Assert.That(result.Earthed, Is.Empty);
        }

        [Test]
        public void OpenBreaker_DeEnergizesEverythingDownstream()
        {
            var model = TestModels.Radial();
            var switching = TestModels.Switching(model);

            switching.Execute(SwitchCommand.Open("L_CB"));

            var result = switching.Energization;
            Assert.That(result.IsEnergized("IN"), Is.True);
            Assert.That(result.IsEnergized("L_CT"), Is.True);
            Assert.That(result.IsEnergized("L_CB"), Is.False);
            Assert.That(result.IsEnergized("BUS"), Is.False);
            Assert.That(result.IsEnergized("F"), Is.False);
        }

        [Test]
        public void UnavailableSource_LeavesSubstationDead()
        {
            var model = TestModels.Radial();
            model.SetSourceAvailable("IN", false);

            var result = new EnergizationAnalyzer().Analyze(model);

            Assert.That(result.EnergizedCount, Is.Zero);
        }

        [Test]
        public void ClosedEarthingSwitch_EarthsTheIsolatedSection()
        {
            var model = TestModels.Radial();
            var switching = TestModels.Switching(model);
            switching.Execute(SwitchCommand.Open("L_CB"));
            switching.Execute(SwitchCommand.Open("L_DS"));

            var result = switching.Execute(SwitchCommand.Close("L_ES"));

            Assert.That(result.Succeeded, Is.True, result.ToString());
            Assert.That(switching.Energization.IsEarthed("L_CT"), Is.True);
            Assert.That(switching.Energization.IsEarthed("BUS"), Is.False);
            Assert.That(switching.Energization.IsEarthed("IN"), Is.False);
            Assert.That(switching.Energization.HasEarthFault(), Is.False);
        }

        [Test]
        public void Conducts_FollowsSwitchState()
        {
            var breaker = new Equipment("CB", "CB", EquipmentType.CircuitBreaker, "B", 20f, default, switchState: SwitchState.Open);
            var earth = new Equipment("ES", "ES", EquipmentType.EarthingSwitch, "B", 20f, default);
            var busbar = new Equipment("BB", "BB", EquipmentType.Busbar, string.Empty, 20f, default);

            Assert.That(EnergizationAnalyzer.Conducts(breaker), Is.False);
            Assert.That(EnergizationAnalyzer.Conducts(earth), Is.False);
            Assert.That(EnergizationAnalyzer.Conducts(busbar), Is.True);
        }

        #endregion
    }
}
