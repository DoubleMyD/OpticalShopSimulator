using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

/*
 * UIEffectFlash:
 * Briefly changes the color of a UI element and fades it back to original.
 * 
 * HOW TO USE:
 * 1. Attach to a UI element with a Graphic component (Image, Text).
 * 2. Set the 'Flash Color' (e.g., Red for damage, White for highlight).
 * 3. Call Flash().
 * 
 * BEST FOR: Indicating damage, low health warnings, or highlighting a newly updated task.
 */
public class UIEffectFlash : MonoBehaviour
{
    [SerializeField] private Graphic targetGraphic;
    [SerializeField] private Color flashColor = Color.white;
    [SerializeField] private float duration = 0.2f;

    private Color _originalColor;

    private void Awake()
    {
        if (targetGraphic == null) targetGraphic = GetComponent<Graphic>();
        if (targetGraphic != null) _originalColor = targetGraphic.color;
    }

    public void Flash()
    {
        if (targetGraphic == null) return;
        targetGraphic.DOKill();
        targetGraphic.color = flashColor;
        targetGraphic.DOColor(_originalColor, duration).SetUpdate(true);
    }
}
