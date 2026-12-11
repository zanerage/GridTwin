using System;
using GridTwin.Domain.Session;
using GridTwin.Runtime.Config;
using GridTwin.Runtime.Interaction;
using GridTwin.Runtime.Platform;
using GridTwin.Runtime.UI;
using GridTwin.Runtime.View;
using UnityEngine;
using UnityEngine.UI;

namespace GridTwin.Runtime.Core
{
    [DefaultExecutionOrder(-100)]
    public sealed class GridTwinBootstrap : MonoBehaviour
    {
        #region Inspector

        [Header("Configuration")]
        [Tooltip("Simulation, protection, alarm and XR settings.")]
        [SerializeField] private GridTwinSettings settings;
        [Tooltip("Materials, colours and geometry for the generated equipment.")]
        [SerializeField] private EquipmentVisualCatalog catalog;

        [Header("Scene References")]
        [Tooltip("Chooses between desktop, headset and simulator rigs.")]
        [SerializeField] private XrModeController modeController;
        [Tooltip("Orbit camera used in desktop mode.")]
        [SerializeField] private DesktopCameraController desktopCamera;
        [Tooltip("Mouse and keyboard picking in desktop mode.")]
        [SerializeField] private DesktopPicker desktopPicker;
        [Tooltip("Adds XR interactables and teleport targets.")]
        [SerializeField] private XrEquipmentInteraction xrInteraction;

        [Header("Panels")]
        [Tooltip("Font size of the world space control room panel.")]
        [SerializeField, Min(8)] private int worldPanelFontSize = 26;
        [Tooltip("Font size of the desktop overlay panel.")]
        [SerializeField, Min(8)] private int overlayFontSize = 17;
        [Tooltip("World space panel size in pixels.")]
        [SerializeField] private Vector2 worldPanelSize = new Vector2(900f, 1100f);
        [Tooltip("World space panel scale in metres per pixel.")]
        [SerializeField, Min(0.0001f)] private float worldPanelMetersPerPixel = 0.0016f;

        #endregion

        #region Events

        public event Action<GridTwinBootstrap> Initialized;
        public event Action<string> LoadFailed;

        #endregion

        #region State

        private SubstationPresenter presenter;

        public bool IsReady { get; private set; }
        public string LoadError { get; private set; }
        public TwinSession Session { get; private set; }
        public SelectionModel Selection { get; private set; }
        public TwinCommands Commands { get; private set; }
        public SubstationView View { get; private set; }
        public TwinPanel WorldPanel { get; private set; }
        public TwinPanel OverlayPanel { get; private set; }
        public PresentationMode Mode => modeController != null ? modeController.Mode : PresentationMode.Desktop;

        #endregion

        #region Unity Callbacks

        private void Start()
        {
            Initialize();
        }

        private void Update()
        {
            if (IsReady)
                Session.Tick(Time.deltaTime);
        }

        private void OnDestroy()
        {
            presenter?.Dispose();
            Commands?.Dispose();
        }

        #endregion

        #region Public API

        public void Configure(
            GridTwinSettings twinSettings,
            EquipmentVisualCatalog visualCatalog,
            XrModeController xrModeController,
            DesktopCameraController desktopCameraController,
            DesktopPicker picker,
            XrEquipmentInteraction xrEquipmentInteraction)
        {
            settings = twinSettings;
            catalog = visualCatalog;
            modeController = xrModeController;
            desktopCamera = desktopCameraController;
            desktopPicker = picker;
            xrInteraction = xrEquipmentInteraction;
        }

        #endregion

        #region Private Methods

        private void Initialize()
        {
            if (IsReady)
                return;

            if (settings == null || catalog == null)
            {
                Fail("GridTwin settings or visual catalog is not assigned.");
                return;
            }

            var import = SubstationLoader.LoadFromStreamingAssets(settings.SubstationFile);
            if (!import.Succeeded)
            {
                Fail($"Could not load '{settings.SubstationFile}':\n{import.Report}");
                return;
            }

            Session = new TwinSession(import.Model, settings.ToSessionOptions());
            Selection = new SelectionModel();
            Commands = new TwinCommands(Session, Selection);
            View = new SubstationViewBuilder(catalog).Build(import.Model, transform);
            presenter = new SubstationPresenter(Session, View, Selection);

            var mode = modeController != null
                ? modeController.Apply(settings.ForceXrSimulator || XrModeController.IsSimulatorRequested(settings.XrSimulatorArgument))
                : PresentationMode.Desktop;

            SetUpDesktop();
            SetUpXr();
            SetUpPanels(mode);

            Session.ProduceFrame();
            IsReady = true;
            Debug.Log($"[GridTwin] Loaded '{import.Model.Name}' with {import.Model.Count} items in {mode} mode.");
            Initialized?.Invoke(this);
        }

        private void SetUpDesktop()
        {
            if (desktopCamera != null)
                desktopCamera.Frame(View.YardBounds);
            if (desktopPicker != null && desktopCamera != null)
                desktopPicker.Bind(desktopCamera, Selection, Commands, View);
        }

        private void SetUpXr()
        {
            if (xrInteraction != null)
                xrInteraction.Bind(View, Selection, Commands);

            if (modeController == null || modeController.XrRig == null)
                return;

            var pose = OperatorPose();
            modeController.XrRig.transform.SetPositionAndRotation(pose.position, pose.rotation);
        }

        private Pose OperatorPose()
        {
            var origin = View.ControlRoomAnchor != null ? View.ControlRoomAnchor.position : View.YardBounds.min;
            var standPoint = new Vector3(origin.x, 0f, origin.z + 2f);
            var facing = new Vector3(View.YardBounds.center.x, 0f, View.YardBounds.center.z) - standPoint;
            var rotation = Quaternion.LookRotation(facing.sqrMagnitude > 0.01f ? facing.normalized : Vector3.forward);
            return new Pose(standPoint, rotation);
        }

        private void SetUpPanels(PresentationMode mode)
        {
            if (View.ControlRoomAnchor != null)
            {
                var pose = OperatorPose();
                var eye = pose.position + Vector3.up * 1.6f;
                var panelPosition = eye + pose.rotation * new Vector3(-1.5f, 0f, 2.6f);
                var panelRoot = new GameObject("Control Room Panel Stand").transform;
                panelRoot.SetParent(View.Root.transform, false);
                panelRoot.SetPositionAndRotation(panelPosition, Quaternion.LookRotation(panelPosition - eye));

                var worldCanvas = UiFactory.WorldCanvas("Control Room Panel", panelRoot, worldPanelSize, worldPanelMetersPerPixel);
                worldCanvas.worldCamera = modeController != null ? modeController.ActiveCamera : Camera.main;
                var background = UiFactory.Panel("Background", worldCanvas.transform, new Color(0.06f, 0.08f, 0.11f, 0.94f));
                UiFactory.Stretch(background);
                WorldPanel = background.gameObject.AddComponent<TwinPanel>();
                WorldPanel.Build(Session, Selection, Commands, worldPanelFontSize, false);
            }

            if (mode != PresentationMode.Desktop)
                return;

            var overlay = UiFactory.ScreenCanvas("Desktop Overlay", transform, 10);
            var panel = UiFactory.Panel("Overlay Panel", overlay.transform, new Color(0.05f, 0.07f, 0.1f, 0.86f));
            panel.anchorMin = new Vector2(0f, 1f);
            panel.anchorMax = new Vector2(0f, 1f);
            panel.pivot = new Vector2(0f, 1f);
            panel.anchoredPosition = new Vector2(16f, -16f);
            panel.sizeDelta = new Vector2(520f, 0f);
            var fitter = panel.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            OverlayPanel = panel.gameObject.AddComponent<TwinPanel>();
            OverlayPanel.Build(Session, Selection, Commands, overlayFontSize, true);
        }

        private void Fail(string message)
        {
            LoadError = message;
            Debug.LogError($"[GridTwin] {message}");

            var canvas = UiFactory.ScreenCanvas("Load Error", transform, 100);
            var panel = UiFactory.Panel("Error Panel", canvas.transform, new Color(0.25f, 0.04f, 0.04f, 0.95f));
            UiFactory.Stretch(panel);
            var label = UiFactory.Label("Error", panel, 24, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            UiFactory.Stretch((RectTransform)label.transform);
            label.text = $"GridTwin could not start\n\n{message}";

            LoadFailed?.Invoke(message);
        }

        #endregion
    }
}
