using UnityEngine;

namespace Blocks.Gameplay.Stations.CustomerDesk
{
    /// <summary>Lightweight component to tag GameObjects with an economy itemId for BowlComponent detection.</summary>
    public class ItemDataProxy : MonoBehaviour
    {
        [SerializeField] private SGlassesItemDefinition itemDefinition;
        private string m_runtimeId;

        public string ItemId => !string.IsNullOrEmpty(m_runtimeId) ? m_runtimeId : itemDefinition?.itemId;

        public void SetRuntimeId(string id) => m_runtimeId = id;
    }
}
