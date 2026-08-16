using UnityEngine;

namespace Blocks.Gameplay.Stations.CustomerDesk
{
    /// <summary>Lightweight component to tag GameObjects with an economy itemId for BowlComponent detection.</summary>
    public class ItemDataProxy : MonoBehaviour
    {
        [SerializeField] private SItemDefinition itemDefinition;

        public string ItemId => itemDefinition.itemId;
    }
}
