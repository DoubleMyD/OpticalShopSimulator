using UnityEngine;

[CreateAssetMenu(fileName = "SGlassesItemDefinition", menuName = "Economy/Glasses Item Definition")]
public class SGlassesItemDefinition : ScriptableObject
{
    public string itemId;
    public string displayName;
    public float baseCost;              // ordering cost to player
    public int suggestedRetail;         // authoritative whole-dollar P_sug (GDD §§4 & 7.1)
    public int tier = 1;                // catalog tier (1..3)
    public int requiredRepLevel = 1;    // Shop Reputation unlock level (GDD §13)
    public float fairPriceMin;          // lower bound of reasonable pricing
    public float fairPriceMax;          // upper bound of reasonable pricing
    public ItemCategory category;
    public UnlockType requiredUnlock;  // optional: determines shop availability gating

    // Runtime/Editor references (populate in Editor)
    public GameObject previewPrefab;    // 3D preview for laptop UI
    public Sprite uiSprite;             // icon for laptop UI
}
