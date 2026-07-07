using UnityEngine;
using System;

public abstract class UIScreenEffectBase : MonoBehaviour
{
    public abstract void PlayShowEffect(Action onComplete);
    public abstract void PlayHideEffect(Action onComplete);
}
