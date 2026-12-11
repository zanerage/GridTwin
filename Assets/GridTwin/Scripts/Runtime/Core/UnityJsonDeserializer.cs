using GridTwin.Domain.Import;
using UnityEngine;

namespace GridTwin.Runtime.Core
{
    public sealed class UnityJsonDeserializer : IJsonDeserializer
    {
        #region Public API

        public T Deserialize<T>(string json) where T : class
        {
            return JsonUtility.FromJson<T>(json);
        }

        #endregion
    }
}
