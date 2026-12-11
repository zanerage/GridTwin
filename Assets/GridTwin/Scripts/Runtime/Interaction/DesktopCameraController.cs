using UnityEngine;
using UnityEngine.InputSystem;

namespace GridTwin.Runtime.Interaction
{
    [RequireComponent(typeof(Camera))]
    public sealed class DesktopCameraController : MonoBehaviour
    {
        #region Inspector

        [Header("Orbit")]
        [Tooltip("Degrees per pixel of mouse movement while orbiting.")]
        [SerializeField] private float orbitSpeed = 0.25f;
        [Tooltip("Lowest camera pitch in degrees.")]
        [SerializeField] private float minPitch = 8f;
        [Tooltip("Highest camera pitch in degrees.")]
        [SerializeField] private float maxPitch = 85f;

        [Header("Zoom")]
        [Tooltip("Distance change per scroll step as a fraction of the current distance.")]
        [SerializeField] private float zoomStep = 0.1f;
        [Tooltip("Closest distance to the pivot.")]
        [SerializeField] private float minDistance = 4f;
        [Tooltip("Furthest distance from the pivot.")]
        [SerializeField] private float maxDistance = 220f;

        [Header("Pan")]
        [Tooltip("Pan speed as a fraction of the distance per pixel.")]
        [SerializeField] private float panSpeed = 0.0015f;
        [Tooltip("Keyboard move speed in metres per second at 50 metres distance.")]
        [SerializeField] private float keyboardSpeed = 25f;

        [Header("Smoothing")]
        [Tooltip("Higher values follow input faster.")]
        [SerializeField] private float smoothing = 12f;

        #endregion

        #region State

        private Vector3 pivot;
        private float yaw = 35f;
        private float pitch = 40f;
        private float distance = 80f;
        private Vector3 smoothedPivot;
        private float smoothedDistance;

        public Camera Camera { get; private set; }
        public Vector3 Pivot => pivot;
        public float Distance => distance;

        #endregion

        #region Unity Callbacks

        private void Awake()
        {
            Camera = GetComponent<Camera>();
            smoothedPivot = pivot;
            smoothedDistance = distance;
        }

        private void LateUpdate()
        {
            ReadInput(Time.unscaledDeltaTime);
            var blend = 1f - Mathf.Exp(-smoothing * Time.unscaledDeltaTime);
            smoothedPivot = Vector3.Lerp(smoothedPivot, pivot, blend);
            smoothedDistance = Mathf.Lerp(smoothedDistance, distance, blend);
            ApplyTransform();
        }

        #endregion

        #region Public API

        public void Frame(Bounds bounds)
        {
            yaw = 30f;
            pitch = 38f;
            var size = bounds.extents.magnitude;
            var screenLeft = Quaternion.Euler(0f, yaw, 0f) * Vector3.left;
            pivot = new Vector3(bounds.center.x, 0f, bounds.center.z) + screenLeft * (size * 0.12f);
            distance = Mathf.Clamp(size * 1.35f, minDistance, maxDistance);
            smoothedPivot = pivot;
            smoothedDistance = distance;
            ApplyTransform();
        }

        public void Focus(Vector3 worldPoint, float focusDistance)
        {
            pivot = worldPoint;
            distance = Mathf.Clamp(focusDistance, minDistance, maxDistance);
        }

        #endregion

        #region Private Methods

        private void ReadInput(float deltaTime)
        {
            var mouse = Mouse.current;
            if (mouse != null)
            {
                var delta = mouse.delta.ReadValue();
                if (mouse.rightButton.isPressed)
                {
                    yaw += delta.x * orbitSpeed;
                    pitch = Mathf.Clamp(pitch - delta.y * orbitSpeed, minPitch, maxPitch);
                }

                if (mouse.middleButton.isPressed)
                    Pan(new Vector2(-delta.x, -delta.y) * panSpeed * distance);

                var scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f)
                    distance = Mathf.Clamp(distance * (1f - Mathf.Sign(scroll) * zoomStep), minDistance, maxDistance);
            }

            var keyboard = Keyboard.current;
            if (keyboard == null)
                return;

            var move = Vector2.zero;
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) move.y += 1f;
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) move.y -= 1f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) move.x += 1f;
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) move.x -= 1f;
            if (move.sqrMagnitude > 0f)
                Pan(move.normalized * keyboardSpeed * (distance / 50f) * deltaTime);
        }

        private void Pan(Vector2 screenDelta)
        {
            var rotation = Quaternion.Euler(0f, yaw, 0f);
            pivot += rotation * new Vector3(screenDelta.x, 0f, screenDelta.y);
        }

        private void ApplyTransform()
        {
            var rotation = Quaternion.Euler(pitch, yaw, 0f);
            transform.SetPositionAndRotation(smoothedPivot - rotation * Vector3.forward * smoothedDistance, rotation);
        }

        #endregion
    }
}
