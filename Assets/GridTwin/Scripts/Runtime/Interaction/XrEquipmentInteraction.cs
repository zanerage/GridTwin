using GridTwin.Runtime.Core;
using GridTwin.Runtime.View;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace GridTwin.Runtime.Interaction
{
    public sealed class XrEquipmentInteraction : MonoBehaviour
    {
        #region Inspector

        [Header("Teleport")]
        [Tooltip("Interaction layer index used by the XR Origin teleport interactor.")]
        [SerializeField, Range(0, 31)] private int teleportLayerIndex = 31;

        #endregion

        #region State

        private SelectionModel selection;
        private TwinCommands commands;

        public int InteractableCount { get; private set; }

        #endregion

        #region Public API

        public void Bind(SubstationView view, SelectionModel selectionModel, TwinCommands twinCommands)
        {
            selection = selectionModel;
            commands = twinCommands;

            foreach (var equipmentView in view.Equipment)
                AddInteractable(equipmentView);

            if (view.Ground != null && view.Ground.GetComponent<TeleportationArea>() == null)
            {
                var area = view.Ground.AddComponent<TeleportationArea>();
                area.interactionLayers = 1 << teleportLayerIndex;
            }
        }

        #endregion

        #region Private Methods

        private void AddInteractable(EquipmentView equipmentView)
        {
            var interactable = equipmentView.gameObject.GetComponent<XRSimpleInteractable>();
            if (interactable == null)
                interactable = equipmentView.gameObject.AddComponent<XRSimpleInteractable>();

            var id = equipmentView.Id;
            interactable.selectEntered.AddListener(_ => selection.Select(id));
            interactable.activated.AddListener(_ =>
            {
                selection.Select(id);
                commands.Operate(id);
            });

            InteractableCount++;
        }

        #endregion
    }
}
