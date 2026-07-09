using System;

[Serializable]
public struct WalletTransaction
{
    public float Amount;
    public ItemCategory ItemType;
    public string ItemName;
    public DateTime Timestamp;

    public WalletTransaction(float amount, ItemCategory type, string itemName)
    {
        Amount = amount;
        ItemType = type;
        ItemName = itemName;
        Timestamp = DateTime.Now;
    }
}

public enum ItemCategory
{
    FramePlastic,
    FrameMetal,
    FramePremiumAcetate,
    LensClear,
    LensBlueCut,
    LensPhotochromic,
    AccessoryMicrofiberCloth,
    AccessoryCleaningSpray,
    AccessoryCase,
    RepairJob,
    SabotagePenalty,
    Other
}
