using System;
using OpticalShop.Application.Ports;
using UnityEngine;

namespace OpticalShop.Adapters.Persistence
{
    /// <summary>
    /// JSON serialization adapter implementing IJsonSerializerPort using Unity JsonUtility.
    /// </summary>
    public class JsonSerializerAdapter : IJsonSerializerPort
    {
        private readonly bool _prettyPrint;

        public JsonSerializerAdapter(bool prettyPrint = true)
        {
            _prettyPrint = prettyPrint;
        }

        public string Serialize<T>(T obj)
        {
            if (obj == null) return string.Empty;
            return JsonUtility.ToJson(obj, _prettyPrint);
        }

        public T Deserialize<T>(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return default;
            return JsonUtility.FromJson<T>(json);
        }
    }
}
