using UnityEngine;

/*
 * UIEffectSound:
 * A simple bridge to play a Sound Effect via the SoundManager.
 * 
 * HOW TO USE:
 * 1. Attach to any object and assign an AudioClip.
 * 2. Trigger Play() when an action occurs.
 * 
 * BEST FOR: Button clicks, hover sounds, or health/dust collection audio feedback.
 */
public class UIEffectSound : MonoBehaviour
{
    [SerializeField] private AudioClip clip;
    [SerializeField] private float pitchRandomness = 0.1f;

    public void Play()
    {
        if (clip != null && SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySFX(clip, pitchRandomness);
        }
    }
}
