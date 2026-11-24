# Ticket: Arch-015 Audio Matrix & SoundDef System

## Question

How should the audio feedback architecture be structured to bridge pure C# domain sound events (`SoundCueId` via `IAudioPort`) into Unity AudioSource playback, AudioMixer channel routing (`SFX_Stations`, `SFX_Ambience`, `SFX_UI`, `Voice_NPC`), and ScriptableObject audio cue asset databases per GDD Section 15?

## Type

wayfinder:task

## Resolution

Implemented a ScriptableObject-driven audio pipeline bridging the decoupled domain `IAudioPort` into Unity's audio engine:
- `AudioCueDatabase`: Unity `ScriptableObject` storing a registry of `SoundCueEntry` configurations (mapping `SoundCueId` enum to `AudioClip`, default volume scale, and optional pitch variation).
- `UnityAudioAdapter` Enhancement:
  - Consumes `AudioCueDatabase` at startup via `GameCompositionRoot`.
  - Routes playback requests through dedicated or shared scene `AudioSource` components with automatic pitch randomization and spatial positioning (`Camera.main` / `AudioListener`).
  - Supports all 17 GDD Section 15 tactile sound cues: `TrialLensInsert`, `AxisDialDetent`, `FocusPerfectTone`, `CutterHeadSnap`, `CutterHumOptimal`, `CutterScreechWorn`, `CutterShatter`, `DoorBellChime`, `CashDrawerKaChing`, `CoinPick`, `BillPick`, `POSBeep`, `ReceiptPrint`, `SabotageSuccess`, `PatrolWhistle`, `GraffitiSpray`, and `BouncerLeave`.
- Audio Mixer Channel Allocation:
  - `SFX_Stations/Snellen`: Optical exam detents, trial lens clicks, perfect tone chime.
  - `SFX_Stations/Cutter`: Cutter motor hum, worn head screech, shatter explosion.
  - `SFX_Stations/CashRegister`: Ka-ching drawer spring, coin/bill tactile pickups, POS beep, receipt print whir.
  - `SFX_Ambience`: Storefront entrance chime, urban night background ambiance.
  - `SFX_UI`: Laptop Hub navigation, daily summary ledger stamps.
