using UnityEngine;
using System;

public class UIScreenMusicEffect : UIScreenEffectBase
{
    [SerializeField] private AudioClip screenMusic;
    [Range(0, 1)][SerializeField] private float musicWeight = 1f;
    [SerializeField] private bool fadeTransition = true;

    public override void PlayShowEffect(Action onComplete)
    {
        if (screenMusic != null && SoundManager.Instance != null)
        {
            SoundManager.Instance.PlayMusic(screenMusic, fadeTransition, pushToHistory: true, volumeWeight: musicWeight);
        }
        onComplete?.Invoke();
    }

    public override void PlayHideEffect(Action onComplete)
    {
        if (screenMusic != null && SoundManager.Instance != null)
        {
            SoundManager.Instance.RestorePreviousMusic(fadeTransition);
        }
        onComplete?.Invoke();
    }
}
