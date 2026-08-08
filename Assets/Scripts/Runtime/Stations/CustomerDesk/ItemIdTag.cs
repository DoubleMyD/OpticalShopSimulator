using UnityEngine;

namespace Blocks.Gameplay.Stations.CustomerDesk
{
    /// <summary>Lightweight component to tag GameObjects with an economy itemId for BowlComponent detection.</summary>
    public class ItemIdTag : MonoBehaviour
    {
        [SerializeField] string itemId;

        public string ItemId => itemId;
    }
}
