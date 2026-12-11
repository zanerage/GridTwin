using System.Collections.Generic;
using GridTwin.Runtime.Core;
using GridTwin.Runtime.View;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace GridTwin.Runtime.Interaction
{
    public sealed class DesktopPicker : MonoBehaviour
    {
        #region Inspector

        [Header("Picking")]
        [Tooltip("Maximum ray length in metres.")]
        [SerializeField] private float maxRayDistance = 600f;
        [Tooltip("Mouse movement in pixels that turns a click into a drag.")]
        [SerializeField] private float dragThreshold = 6f;
        [Tooltip("Seconds between two clicks that count as a double click.")]
        [SerializeField] private float doubleClickTime = 0.35f;

        #endregion

        #region State

        private readonly List<RaycastResult> uiHits = new List<RaycastResult>();
        private DesktopCameraController cameraController;
        private SelectionModel selection;
        private TwinCommands commands;
        private SubstationView view;
        private Vector2 pressPosition;
        private bool pressStartedOverUi;
        private float lastClickTime = -10f;
        private string lastClickedId;

        public bool IsBound => selection != null;

        #endregion

        #region Unity Callbacks

        private void Update()
        {
            if (!IsBound)
                return;

            HandleMouse();
            HandleKeyboard();
        }

        #endregion

        #region Public API

        public void Bind(DesktopCameraController controller, SelectionModel selectionModel, TwinCommands twinCommands, SubstationView substationView)
        {
            cameraController = controller;
            selection = selectionModel;
            commands = twinCommands;
            view = substationView;
        }

        public EquipmentView Pick(Vector2 screenPosition)
        {
            var ray = cameraController.Camera.ScreenPointToRay(screenPosition);
            return Physics.Raycast(ray, out var hit, maxRayDistance) ? hit.collider.GetComponentInParent<EquipmentView>() : null;
        }

        #endregion

        #region Private Methods

        private void HandleMouse()
        {
            var mouse = Mouse.current;
            if (mouse == null)
                return;

            var position = mouse.position.ReadValue();
            if (mouse.leftButton.wasPressedThisFrame)
            {
                pressPosition = position;
                pressStartedOverUi = IsOverUi(position);
            }

            if (!mouse.leftButton.wasReleasedThisFrame || pressStartedOverUi)
                return;
            if ((position - pressPosition).magnitude > dragThreshold)
                return;

            var picked = Pick(position);
            var pickedId = picked != null ? picked.Id : null;
            var isDoubleClick = pickedId != null && pickedId == lastClickedId && Time.unscaledTime - lastClickTime <= doubleClickTime;

            selection.Select(pickedId);
            if (isDoubleClick)
                commands.Operate(pickedId);

            lastClickedId = pickedId;
            lastClickTime = Time.unscaledTime;
        }

        private void HandleKeyboard()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null)
                return;

            if (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame)
                commands.OperateSelected();
            if (keyboard.fKey.wasPressedThisFrame)
                commands.InjectFaultOnSelected();
            if (keyboard.cKey.wasPressedThisFrame)
                commands.ClearFaults();
            if (keyboard.oKey.wasPressedThisFrame)
                commands.ToggleSourceOfSelected();
            if (keyboard.rKey.wasPressedThisFrame)
                commands.Reset();
            if (keyboard.escapeKey.wasPressedThisFrame)
                selection.Clear();
            if (keyboard.zKey.wasPressedThisFrame && view.TryGet(selection.SelectedId, out var selected))
                cameraController.Focus(selected.PrimaryAnchor(), 18f);
        }

        private bool IsOverUi(Vector2 screenPosition)
        {
            var eventSystem = EventSystem.current;
            if (eventSystem == null)
                return false;

            uiHits.Clear();
            eventSystem.RaycastAll(new PointerEventData(eventSystem) { position = screenPosition }, uiHits);
            return uiHits.Count > 0;
        }

        #endregion
    }
}
