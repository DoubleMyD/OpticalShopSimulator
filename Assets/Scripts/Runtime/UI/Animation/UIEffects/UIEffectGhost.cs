using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

/*
 * UIEffectGhost:
 * Spawns a temporary 'ghost' copy of an icon that flies towards a target destination.
 * 
 * HOW TO USE:
 * 1. Attach to a UI icon (e.g., a coin or dust icon).
 * 2. Assign a 'Target Destination' (e.g., the Dust Counter on the HUD).
 * 3. Call SpawnGhost().
 * 
 * BEST FOR: Visualizing 'loot' flying from an interaction point into your inventory counter.
 */
public class UIEffectGhost : MonoBehaviour
{
    [SerializeField] private Image sourceImage;
    [SerializeField] private Transform targetDestination;
    [SerializeField] private float travelDuration = 0.8f;
    [SerializeField] private float fadeDuration = 0.2f;
    [SerializeField] private Ease moveEase = Ease.InQuad;

    private void Awake()
    {
        if (sourceImage == null) sourceImage = GetComponent<Image>();
    }

    public void SpawnGhost()
    {
        if (sourceImage == null || targetDestination == null) return;

        // Create a temporary object for the ghost
        GameObject ghostObj = new GameObject("UIEffect_Ghost");
        
        // Find the root canvas to ensure it draws on top of everything
        Canvas rootCanvas = sourceImage.canvas;
        if (rootCanvas == null) rootCanvas = GetComponentInParent<Canvas>();
        
        ghostObj.transform.SetParent(rootCanvas.transform, false);
        
        // Setup Image
        Image ghostImage = ghostObj.AddComponent<Image>();
        ghostImage.sprite = sourceImage.sprite;
        ghostImage.color = sourceImage.color;
        ghostImage.raycastTarget = false;
        
        // Preserve aspect ratio and size
        ghostImage.preserveAspect = sourceImage.preserveAspect;
        RectTransform sourceRect = sourceImage.rectTransform;
        RectTransform ghostRect = ghostImage.rectTransform;
        ghostRect.sizeDelta = sourceRect.sizeDelta;

        // Initial position (screen space)
        ghostObj.transform.position = sourceImage.transform.position;
        ghostObj.transform.localScale = sourceImage.transform.localScale;

        // Animation Sequence
        Sequence seq = DOTween.Sequence();
        seq.Append(ghostObj.transform.DOMove(targetDestination.position, travelDuration).SetEase(moveEase));
        seq.Join(ghostObj.transform.DOScale(sourceImage.transform.localScale * 0.5f, travelDuration));
        seq.Append(ghostImage.DOFade(0f, fadeDuration));
        seq.OnComplete(() => Destroy(ghostObj));
        seq.SetUpdate(true);
    }
}
