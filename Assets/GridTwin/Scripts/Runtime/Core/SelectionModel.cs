using System;

namespace GridTwin.Runtime.Core
{
    public sealed class SelectionModel
    {
        #region Events

        public event Action<string, string> Changed;

        #endregion

        #region State

        public string SelectedId { get; private set; }
        public bool HasSelection => !string.IsNullOrEmpty(SelectedId);

        #endregion

        #region Public API

        public void Select(string equipmentId)
        {
            if (SelectedId == equipmentId)
                return;

            var previous = SelectedId;
            SelectedId = equipmentId;
            Changed?.Invoke(previous, SelectedId);
        }

        public void Clear()
        {
            Select(null);
        }

        #endregion
    }
}
