# 12 — BoxInterface migration: unbox UI without singleton

Type: grilling
Status: open
Blocked by: 02, 19

## Question

`BoxInterfaceController` (Blocks.Gameplay.UI.BoxInterface, Assets/UI, 7 refs: DeliveryBoxUnboxProvider 5, DeliveryBox 2). API: OpenBoxInterface(DeliveryBox), CloseBoxInterface, RefreshUI, SelectStockItem, ConsumeSelectedItem, SelectedItemId. Uses InventoryManager (3 refs) + EconomyManager?

Depends on 08 (inventory unbox flow) — this ticket decides the UI side of unbox.

Decide:

1. Unbox UI → clean presenter + `UnboxDeliveryUseCase` (missing, likely born in 08) or bridge over legacy BoxInterfaceController?
2. `DeliveryBox` (Inventory) + `DeliveryBoxUnboxProvider` (Framework/Placement) — do they move to Adapters or stay legacy until 17?
3. Item selection + consumption flow: who owns SelectedItemId state — UI controller (legacy) or clean use case?
4. Does BoxInterface survive as a Unity UI panel (fine) with a clean presenter driving it (clean), or full port?

## Answer

<!-- resolution recorded here -->