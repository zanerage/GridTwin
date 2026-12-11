using System.Collections;
using System.Linq;
using GridTwin.Domain.Alarms;
using GridTwin.Domain.Model;
using GridTwin.Domain.Switching;
using GridTwin.Runtime.Core;
using GridTwin.Runtime.Platform;
using GridTwin.Runtime.View;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace GridTwin.Tests.PlayMode
{
    public sealed class GridTwinSceneTests
    {
        #region State

        private const string SceneName = "GridTwin";
        private GridTwinBootstrap bootstrap;

        #endregion

        #region Setup

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);

            var timeout = Time.realtimeSinceStartup + 10f;
            while ((bootstrap = Object.FindAnyObjectByType<GridTwinBootstrap>()) == null || !bootstrap.IsReady)
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(timeout), "Bootstrap did not become ready.");
                Assert.That(bootstrap == null || string.IsNullOrEmpty(bootstrap.LoadError), Is.True, bootstrap?.LoadError);
                yield return null;
            }
        }

        #endregion

        #region Tests

        [Test]
        public void Scene_BuildsOneViewPerEquipment()
        {
            Assert.That(bootstrap.View.Equipment.Count, Is.EqualTo(bootstrap.Session.Model.Count));
            Assert.That(bootstrap.View.Connections.Count, Is.EqualTo(bootstrap.Session.Model.Connections.Count));
            Assert.That(bootstrap.View.Equipment.All(view => view.GetComponent<Collider>() != null), Is.True);
        }

        [Test]
        public void Scene_StartsInDesktopMode_WithoutHeadset()
        {
            var mode = Object.FindAnyObjectByType<XrModeController>();

            Assert.That(mode.Mode, Is.EqualTo(PresentationMode.Desktop));
            Assert.That(mode.ActiveCamera, Is.Not.Null);
            Assert.That(mode.ActiveCamera.isActiveAndEnabled, Is.True);
        }

        [Test]
        public void Scene_MakesEveryEquipmentXrInteractable()
        {
            Assert.That(bootstrap.View.Equipment.All(view => view.GetComponent<XRSimpleInteractable>() != null), Is.True);
        }

        [Test]
        public void InitialState_ShowsLiveConductors()
        {
            Assert.That(View("BB110").ConductorState, Is.EqualTo(ConductorState.Live));
            Assert.That(View("F1").ConductorState, Is.EqualTo(ConductorState.Live));
            Assert.That(View("L1_ES1").DisplayedSwitchState, Is.EqualTo(SwitchState.Open));
        }

        [UnityTest]
        public IEnumerator OpeningBreaker_UpdatesViewAndDeEnergizesFeeder()
        {
            var result = bootstrap.Commands.Operate("F2_CB");
            yield return null;

            Assert.That(result.Succeeded, Is.True, result.ToString());
            Assert.That(View("F2_CB").DisplayedSwitchState, Is.EqualTo(SwitchState.Open));
            Assert.That(View("F2").ConductorState, Is.EqualTo(ConductorState.Dead));
            Assert.That(View("F1").ConductorState, Is.EqualTo(ConductorState.Live));
        }

        [UnityTest]
        public IEnumerator BlockedOperation_IsReportedToTheOperator()
        {
            var result = bootstrap.Commands.Operate("F1_DS");
            yield return null;

            Assert.That(result.Status, Is.EqualTo(SwitchingStatus.Blocked));
            Assert.That(bootstrap.Commands.LastStatus, Does.Contain("BLOCKED").IgnoreCase);
            Assert.That(View("F1_DS").DisplayedSwitchState, Is.EqualTo(SwitchState.Closed));
        }

        [UnityTest]
        public IEnumerator Selection_HighlightsAndShowsDetails()
        {
            bootstrap.Selection.Select("T1");
            yield return new WaitForSeconds(0.3f);

            Assert.That(bootstrap.OverlayPanel.DetailsText, Does.Contain("T1").Or.Contain("Transformer"));
        }

        [UnityTest]
        public IEnumerator FeederOverload_EndsInProtectionTrip()
        {
            bootstrap.Selection.Select("F1");
            Assert.That(bootstrap.Commands.InjectFaultOnSelected(), Is.True);

            for (var frame = 0; frame < 5; frame++)
                bootstrap.Session.ProduceFrame();
            yield return null;

            Assert.That(bootstrap.Session.Model.Get("F1_CB").SwitchState, Is.EqualTo(SwitchState.Open));
            Assert.That(View("F1").ConductorState, Is.EqualTo(ConductorState.Dead));
            Assert.That(bootstrap.Commands.LastStatus, Does.Contain("PROTECTION TRIP"));
        }

        [UnityTest]
        public IEnumerator Reset_RestoresTheViews()
        {
            bootstrap.Commands.Operate("T1_CBLV");
            yield return null;

            bootstrap.Commands.Reset();
            yield return null;

            Assert.That(View("T1_CBLV").DisplayedSwitchState, Is.EqualTo(SwitchState.Closed));
            Assert.That(bootstrap.Session.Alarms.SeverityOf("T1"), Is.EqualTo(AlarmSeverity.None));
        }

        #endregion

        #region Helpers

        private EquipmentView View(string id)
        {
            Assert.That(bootstrap.View.TryGet(id, out var view), Is.True, $"No view for {id}");
            return view;
        }

        #endregion
    }
}
