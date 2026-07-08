using Blocks.Gameplay.Core;
using UnityEngine;

public class UIEffectSound : MonoBehaviour
{
    [SerializeField] private SoundDef soundDef;

    public void Play()
    {
        if (soundDef != null)
            CoreDirector.RequestAudio(soundDef).Play();
    }
}
