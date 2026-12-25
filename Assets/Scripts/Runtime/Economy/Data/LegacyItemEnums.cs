// Legacy economy enums re-homed from the 09 quarantine (LegacyWalletTransaction.cs /
// UnlockType.cs) — SGlassesItemDefinition / SFurnitureItemDefinition (kept live per 09)
// serialize item definitions, and StationCatalog indexes items by (int)category. The 18 SO
// sweep made the quarantine folder non-compiling, so the enums needed a live home. Values
// are the original legacy ones (int keys are load-bearing for the SO assets).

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

public enum UnlockType
{
    None,
    // Frames
    MetalFrames,
    PremiumAcetate,
    // Lenses
    BlueCutLenses,
    PhotochromicLenses,
    // Machines
    LensCutterT2,
    RepairBenchT2,
    AllMachinesMaxed,
    // Game milestones
    BombUnlocked,
    Rival1Appears,
    Rival2Appears,
}