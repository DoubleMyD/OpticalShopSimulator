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
        BouncerLeave
    }

    /// <summary>
    /// Port for triggering tactile and spatial audio feedback (GDD Section 15).
    /// Pure C# interface.
    /// </summary>
    public interface IAudioPort
    {
        void PlayCue(SoundCueId cueId, float volume = 1f);
    }
}

