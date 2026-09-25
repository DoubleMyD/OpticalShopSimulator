using UnityEngine;

namespace Blocks.Gameplay.Economy.Data
{
    public enum PlacementConstraint
    {
        None,
        FloorOnly,
        WallOnly,
        AnySurface
    }

    [CreateAssetMenu(fileName = "SFurnitureItemDefinition", menuName = "Economy/Furniture Item Definition")]
    public class SFurnitureItemDefinition : ScriptableObject
    {
        [Header("Identity")]
        public string itemId;
        public string displayName;
        
        [Header("Economy")]
        public float baseCost;

        [Header("Placement Rules")]
        public PlacementConstraint placementConstraint = PlacementConstraint.FloorOnly;

        [Header("Prefabs")]
        [Tooltip("The holographic preview instantiated during placement mode.")]
        public GameObject ghostPrefab;
        [Tooltip("The physical object instantiated upon placement confirmation.")]
        public GameObject placedPrefab;
        
        [Header("UI")]
        [Tooltip("Icon used in the laptop catalog.")]
        public Sprite uiSprite;
    }
}
