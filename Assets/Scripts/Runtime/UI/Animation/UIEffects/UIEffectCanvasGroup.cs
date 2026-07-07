using UnityEngine;
using DG.Tweening;

/*
 * UIEffectCanvasGroup:
 * Fades the transparency (alpha) of a UI element.
 * 
 * HOW TO USE:
 * 1. Attach to any UI object (requires a CanvasGroup component).
 * 2. Configure 'Target Alpha'.
 * 3. Call FadeIn() or FadeOut().
 * 
 * BEST FOR: Showing/hiding task descriptions, tooltips, or warning icons softy.
 */
[RequireComponent(typeof(CanvasGroup))]
public class UIEffectCanvasGroup : MonoBehaviour
{
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private float duration = 0.3f;
    
    private void Awake()
    {
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
    }

    public void FadeIn() => Fade(1f);
    public void FadeOut() => Fade(0f);

    public void Fade(float targetAlpha)
    {
        if (canvasGroup == null) return;
        canvasGroup.DOKill();
        canvasGroup.DOFade(targetAlpha, duration).SetUpdate(true);
    }
}
