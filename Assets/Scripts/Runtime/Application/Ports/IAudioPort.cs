namespace OpticalShop.Application.Ports
{
    public enum SoundCueId
    {
        // Existing serialized indices (0..21) preserved intact for AudioCueDatabase.asset compatibility.
        TrialLensInsert = 0,
        AxisDialDetent = 1,
        FocusPerfectTone = 2,
        CutterHeadSnap = 3,
        CutterHumOptimal = 4,
        CutterScreechWorn = 5,
        CutterShatter = 6,
        DoorBellChime = 7,
        CashDrawerKaChing = 8,
        CoinPick = 9,
        BillPick = 10,
        POSBeep = 11,
        ReceiptPrint = 12,
        SabotageSuccess = 13,
        PatrolWhistle = 14,
        GraffitiSpray = 15,
        BouncerLeave = 16,
        ExamCompletedChime = 17,
        SleepSnore = 18,
        // Footstep/Eliminated: migrated multi-clip SoundDefs (01 Q6). SoundCueEntry.cueId is
        // enum-typed, so the clip-list DB rows for these cues require enum values.
        Footstep = 19,
        Eliminated = 20,
        ClosingBell = 21,

        // Master GDD §15 expansion cues (22..37) appended strictly at end.
        OccluderSlide = 22,
        RepairScrewDriver = 23,
        RepairBendCreak = 24,
        RepairPartSnap = 25,
        RepairSlip = 26,
        RepairComplete = 27,
        ImpulsePick = 28,
        CashDrop = 29,
        SecurityWhistle = 30,
        SignFlip = 31,
        GraffitiScrub = 32,
        SabotageSpray = 33,
        SabotageGlue = 34,
        SabotageLabelSwap = 35,
        LevelUp = 36,
        CustomerWalkout = 37
    }

    /// <summary>
    /// Port for triggering tactile and spatial audio feedback (GDD Section 15).
    /// Pure C# interface.
    /// </summary>
    public interface IAudioPort
    {
        /// <summary>
        /// Plays a cue in 2D (existing behavior). Positional variants are provided by
        /// UnityAudioAdapterExtensions.PlayCue (Adapters assembly) because this assembly
        /// has noEngineReferences and cannot name UnityEngine types.
        /// </summary>
        void PlayCue(SoundCueId cueId, float volume = 1f);

        /// <summary>
        /// Stops all audio currently playing the given cue.
        /// </summary>
        void StopCue(SoundCueId cueId);
    }
}

