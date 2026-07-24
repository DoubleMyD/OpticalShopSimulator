using System.Collections;
using System.Collections.Generic;
using Blocks.Gameplay.Core;
using UnityEngine;

public class ActivateObjectsEffect : MonoBehaviour, IInteractionEffect
{
    [Header("Effect Timing")]
    [Tooltip("When this effect should be applied.")]
    [SerializeField] private EffectTiming timing = EffectTiming.OnSuccess;

    [Header("Objects to Activate")]
    [Tooltip("The objects to activate when this interaction is triggered.")]
    [SerializeField] private List<GameObject> objectsToActivate;

    [Header("Effect Settings")]
    [Tooltip("The priority of this effect in the interaction chain. Higher values are executed first.")]
    [SerializeField] private int priority = 10;

    public int Priority => priority;

    public EffectTiming Timing => timing;

    private void ActivateObjects()
    {
        foreach (var obj in objectsToActivate)
        {
            if (obj != null)
            {
                obj.SetActive(true);
            }
        }
    }

    public IEnumerator ApplyEffect(GameObject interactor, GameObject interactable)
    {
        ActivateObjects();
        yield return null;
    }

    public void CancelEffect(GameObject interactor) { }
}
