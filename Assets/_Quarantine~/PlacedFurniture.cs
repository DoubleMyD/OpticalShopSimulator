using UnityEngine;

namespace Blocks.Gameplay.Placement.GridPlacement
{
    /// <summary>
    /// Attached to placed furniture in the world. Handles persistence 
    /// and allowing the player to pick it back up.
    /// </summary>
    public class PlacedFurniture : MonoBehaviour
    {
        [Tooltip("The ID used to save and load this specific furniture type.")]
        public string furnitureItemId;

        private void Start()
        {
            // TODO: If this is a seating object, register with CustomerManager / NavMesh
        }

        private void OnDestroy()
        {
            // TODO: Unregister if destroyed / picked up
        }
        
        /// <summary>
        /// Called when the player presses F on this object
        /// </summary>
        public void OnPickedUp()
        {
            // Normally you would trigger the FurniturePlacementAddon to start placement 
            // with this furniture's ID, and destroy this instance.
            Destroy(gameObject);
        }
    }
}
