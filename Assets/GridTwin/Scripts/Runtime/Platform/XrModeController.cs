using System;
using System.Linq;
using UnityEngine;
using UnityEngine.XR.Management;

namespace GridTwin.Runtime.Platform
{
    public enum PresentationMode
    {
        Desktop,
        Xr,
        XrSimulator
    }

    public sealed class XrModeController : MonoBehaviour
    {
        #region Inspector

        [Header("Rigs")]
        [Tooltip("Desktop camera rig. Active when no XR device runs.")]
        [SerializeField] private GameObject desktopRig;
        [Tooltip("XR Origin rig. Active with a headset or the simulator.")]
        [SerializeField] private GameObject xrRig;
        [Tooltip("Camera inside the XR Origin rig.")]
        [SerializeField] private Camera xrCamera;

        [Header("Simulator")]
        [Tooltip("XR Interaction Simulator prefab spawned when simulator mode is requested.")]
        [SerializeField] private GameObject xrSimulatorPrefab;

        #endregion

        #region Events

        public event Action<PresentationMode> ModeChanged;

        #endregion

        #region State

        private GameObject simulatorInstance;

        public PresentationMode Mode { get; private set; } = PresentationMode.Desktop;
        public GameObject XrRig => xrRig;
        public bool IsXr => Mode != PresentationMode.Desktop;

        public Camera ActiveCamera
        {
            get
            {
                if (IsXr && xrCamera != null)
                    return xrCamera;

                return desktopRig != null ? desktopRig.GetComponentInChildren<Camera>(true) : Camera.main;
            }
        }

        #endregion

        #region Public API

        public PresentationMode Apply(bool simulatorRequested)
        {
            var mode = IsXrDeviceRunning()
                ? PresentationMode.Xr
                : simulatorRequested && xrRig != null ? PresentationMode.XrSimulator : PresentationMode.Desktop;

            SetMode(mode);
            return mode;
        }

        public void SetMode(PresentationMode mode)
        {
            Mode = mode;
            if (desktopRig != null)
                desktopRig.SetActive(mode == PresentationMode.Desktop);
            if (xrRig != null)
                xrRig.SetActive(mode != PresentationMode.Desktop);

            if (mode == PresentationMode.XrSimulator && simulatorInstance == null && xrSimulatorPrefab != null)
                simulatorInstance = Instantiate(xrSimulatorPrefab);

            ModeChanged?.Invoke(mode);
        }

        public void Configure(GameObject desktop, GameObject xr, Camera xrRigCamera, GameObject simulatorPrefab)
        {
            desktopRig = desktop;
            xrRig = xr;
            xrCamera = xrRigCamera;
            xrSimulatorPrefab = simulatorPrefab;
        }

        public static bool IsSimulatorRequested(string argument)
        {
            return !string.IsNullOrEmpty(argument)
                && Environment.GetCommandLineArgs().Any(arg => string.Equals(arg, argument, StringComparison.OrdinalIgnoreCase));
        }

        public static bool IsXrDeviceRunning()
        {
            var settings = XRGeneralSettings.Instance;
            return settings != null && settings.Manager != null && settings.Manager.activeLoader != null;
        }

        #endregion
    }
}
