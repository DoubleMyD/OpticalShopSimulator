using OpticalShop.Adapters.Composition;
using OpticalShop.Application.Ports;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OpticalShop.Adapters.Audio
{
    /// <summary>
    /// Interactive test runner for Arch-018: validates audio matrix cues,
    /// pitch variations, and mixer routing in TestScene_Audio.unity.
    /// </summary>
    public class AudioTestRunner : MonoBehaviour
    {
        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;

            var compRoot = GameCompositionRoot.Instance;
            var audioPort = compRoot?.AudioPort;
            if (audioPort == null) return;

            if (keyboard.digit1Key.wasPressedThisFrame)
            {
                Debug.Log("[AudioTestRunner] Key 1: Triggering DoorBellChime");
                audioPort.PlayCue(SoundCueId.DoorBellChime);
            }
            else if (keyboard.digit2Key.wasPressedThisFrame)
            {
                Debug.Log("[AudioTestRunner] Key 2: Triggering AxisDialDetent");
                audioPort.PlayCue(SoundCueId.AxisDialDetent);
            }
            else if (keyboard.digit3Key.wasPressedThisFrame)
            {
                Debug.Log("[AudioTestRunner] Key 3: Triggering CutterHumOptimal");
                audioPort.PlayCue(SoundCueId.CutterHumOptimal);
            }
            else if (keyboard.digit4Key.wasPressedThisFrame)
            {
                Debug.Log("[AudioTestRunner] Key 4: Triggering CutterShatter");
                audioPort.PlayCue(SoundCueId.CutterShatter);
            }
            else if (keyboard.digit5Key.wasPressedThisFrame)
            {
                Debug.Log("[AudioTestRunner] Key 5: Triggering FocusPerfectTone");
                audioPort.PlayCue(SoundCueId.FocusPerfectTone);
            }
            else if (keyboard.digit6Key.wasPressedThisFrame)
            {
                Debug.Log("[AudioTestRunner] Key 6: Triggering CutterScreechWorn");
                audioPort.PlayCue(SoundCueId.CutterScreechWorn);
            }
            else if (keyboard.digit7Key.wasPressedThisFrame)
            {
                Debug.Log("[AudioTestRunner] Key 7: Triggering TrialLensInsert (Pitch Variation)");
                audioPort.PlayCue(SoundCueId.TrialLensInsert);
            }
            else if (keyboard.digit8Key.wasPressedThisFrame)
            {
                Debug.Log("[AudioTestRunner] Key 8: Triggering CutterHeadSnap");
                audioPort.PlayCue(SoundCueId.CutterHeadSnap);
            }
            else if (keyboard.digit9Key.wasPressedThisFrame)
            {
                Debug.Log("[AudioTestRunner] Key 9: Triggering POSBeep");
                audioPort.PlayCue(SoundCueId.POSBeep);
            }
        }

        private void OnGUI()
        {
            GUI.Box(new Rect(20, 20, 360, 280), "Arch-018: Audio Matrix Test Runner");
            GUI.Label(new Rect(30, 45, 340, 20), "Press [1]: DoorBellChime (Shop Door Sign)");
            GUI.Label(new Rect(30, 65, 340, 20), "Press [2]: AxisDialDetent (Snellen 10° Dial)");
            GUI.Label(new Rect(30, 85, 340, 20), "Press [3]: CutterHumOptimal (Lens Cutter Spin)");
            GUI.Label(new Rect(30, 105, 340, 20), "Press [4]: CutterShatter (Catastrophic Break)");
            GUI.Label(new Rect(30, 125, 340, 20), "Press [5]: FocusPerfectTone (Exam / Perfect Fit)");
            GUI.Label(new Rect(30, 145, 340, 20), "Press [6]: CutterScreechWorn (Worn Tool Alert)");
            GUI.Label(new Rect(30, 165, 340, 20), "Press [7]: TrialLensInsert (Pitch Modulated)");
            GUI.Label(new Rect(30, 185, 340, 20), "Press [8]: CutterHeadSnap (Tool Assembly)");
            GUI.Label(new Rect(30, 205, 340, 20), "Press [9]: POSBeep (Contactless Payment)");
            GUI.Label(new Rect(30, 235, 340, 30), "Status: Check Unity Console & AudioMixer Meters");
        }
    }
}
