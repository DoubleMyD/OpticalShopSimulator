# Ticket: Arch-030 Master Scene Station Bridges & Audio Routing

- **Type:** `wayfinder:task`
- **Status:** Open
- **Assignee:** Unassigned
- **Prerequisites:** Arch-028, D-Arch-020, D-Arch-021, D-Arch-022, D-Arch-023
- **Scene Target:** `Assets/Scenes/OpticalShop.unity`

## Question

How do we attach and wire `SnellenStationBridge`, `LensCutterStationBridge`, `RepairBenchStationBridge`, and `CashRegisterStationBridge` onto the existing station GameObjects in `OpticalShop.unity` (`ExamChairStation`, `LensCutterStation`, `RepairWorkbenchStation`, `DeskStation`) with SFX AudioMixer routing?

## Scope & Findings from Arch-020 to Arch-023
- Wire child transforms/lights/animators (`_axisDialTransform`, `_spindleTransform`, `_ledGreen`/`Yellow`/`Red`, `_cashDrawerAnimator`, `ReceiptSlot`, etc.) and SFX `AudioSource`s on each station in `OpticalShop.unity`.
- Decide whether `LensCutterStationBridge._shatterLensPrefab` should be wired to a raw lens mesh prefab for visual shatter feedback (left null in `TestScene_LensCutter.unity`).
- Verify each station bridge in `OpticalShop.unity` Play mode without breaking existing player interaction triggers.
