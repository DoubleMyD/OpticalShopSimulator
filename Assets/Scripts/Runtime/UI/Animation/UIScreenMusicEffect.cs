using UnityEngine;
using Blocks.Gameplay.Core;
using System;

public class UIScreenMusicEffect : UIScreenEffectBase
{
    [SerializeField] private SoundDef musicSound;
    [Range(0, 1)][SerializeField] private float musicWeight = 1f;
    [SerializeField] private bool fadeTransition = true;

    public override void PlayShowEffect(Action onComplete)
    {
        if (musicSound != null)
            CoreDirector.RequestAudio(musicSound).Play();
        onComplete?.Invoke();
    }

    public override void PlayHideEffect(Action onComplete)
    {
        if (musicSound != null)
            CoreDirector.RequestAudio(musicSound).Play();
        onComplete?.Invoke();
    }
}
