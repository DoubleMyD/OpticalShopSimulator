namespace OpticalShop.Application.Ports
{
    public enum SoundCueId
    {
        TrialLensInsert,
        AxisDialDetent,
        FocusPerfectTone,
        CutterHeadSnap,
        CutterHumOptimal,
        CutterScreechWorn,
        CutterShatter,
        DoorBellChime,
        CashDrawerKaChing,
        CoinPick,
        BillPick,
        POSBeep,
        ReceiptPrint,
        SabotageSuccess,
        PatrolWhistle,
        GraffitiSpray,
        BouncerLeave,
        ExamCompletedChime,
        SleepSnore,
        // Footstep/Eliminated: migrated multi-clip SoundDefs (01 Q6). SoundCueEntry.cueId is
        // enum-typed, so the clip-list DB rows for these cues require enum values — the original
        // 17-value enum (01: +ExamCompletedChime -> 18) cannot express them. See ticket 19
        // Resolution for this deviation (21 values total).
        Footstep,
        Eliminated,
        ClosingBell = 21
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

