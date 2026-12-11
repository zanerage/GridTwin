using System;
using System.Collections;
using System.Globalization;
using System.IO;
using GridTwin.Runtime.Core;
using UnityEngine;

namespace GridTwin.Runtime.Platform
{
    public sealed class CommandLineScreenshot : MonoBehaviour
    {
        #region Inspector

        [Header("Arguments")]
        [Tooltip("Command line argument followed by the output PNG path.")]
        [SerializeField] private string pathArgument = "-screenshot";
        [Tooltip("Optional argument followed by an equipment id to select before capturing.")]
        [SerializeField] private string selectArgument = "-screenshotSelect";
        [Tooltip("Optional argument followed by an equipment id to inject its default fault into.")]
        [SerializeField] private string faultArgument = "-screenshotFault";
        [Tooltip("Optional argument followed by the number of seconds to wait before capturing.")]
        [SerializeField] private string delayArgument = "-screenshotDelay";

        [Header("Capture")]
        [Tooltip("Seconds to wait after the twin is ready when no delay argument is given.")]
        [SerializeField, Min(0f)] private float defaultDelaySeconds = 3f;
        [Tooltip("Seconds to wait for the twin to finish loading before giving up.")]
        [SerializeField, Min(1f)] private float readyTimeoutSeconds = 20f;

        #endregion

        #region Unity Callbacks

        private void Start()
        {
            var path = ArgumentValue(pathArgument);
            if (!string.IsNullOrWhiteSpace(path))
                StartCoroutine(Capture(Path.GetFullPath(path)));
        }

        #endregion

        #region Private Methods

        private IEnumerator Capture(string path)
        {
            var bootstrap = FindAnyObjectByType<GridTwinBootstrap>();
            var deadline = Time.realtimeSinceStartup + readyTimeoutSeconds;
            while (bootstrap != null && !bootstrap.IsReady && Time.realtimeSinceStartup < deadline)
                yield return null;

            if (bootstrap != null && bootstrap.IsReady)
            {
                var fault = ArgumentValue(faultArgument);
                if (!string.IsNullOrWhiteSpace(fault))
                    bootstrap.Session.InjectDefaultFault(fault);

                var select = ArgumentValue(selectArgument);
                if (!string.IsNullOrWhiteSpace(select))
                    bootstrap.Selection.Select(select);
            }

            var delay = float.TryParse(ArgumentValue(delayArgument), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) ? parsed : defaultDelaySeconds;
            yield return new WaitForSecondsRealtime(Mathf.Max(0f, delay));
            yield return new WaitForEndOfFrame();

            var directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            ScreenCapture.CaptureScreenshot(path);
            yield return null;
            yield return null;
            Debug.Log($"[GridTwin] Screenshot saved to {path}");
            Application.Quit(0);
        }

        private static string ArgumentValue(string name)
        {
            var args = Environment.GetCommandLineArgs();
            for (var index = 0; index < args.Length - 1; index++)
            {
                if (string.Equals(args[index], name, StringComparison.OrdinalIgnoreCase))
                    return args[index + 1];
            }

            return null;
        }

        #endregion
    }
}
