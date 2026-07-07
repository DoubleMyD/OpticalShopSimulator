using UnityEngine;
using DG.Tweening;

/*
 * UIEffectShake:
 * Shakes the position of a UI element.
 * 
 * HOW TO USE:
 * 1. Attach to any UI element.
 * 2. Configure 'Strength' (how far it moves) and 'Vibrato' (how fast it vibrates).
 * 3. Call Play().
 * 
 * BEST FOR: High-impact damage, taking a hit, or "Invalid Action" notifications.
 */
public class UIEffectShake : MonoBehaviour
{
    [SerializeField] private float duration = 0.5f;
    [SerializeField] private float strength = 10f;
    [SerializeField] private int vibrato = 10;
    [SerializeField] private float randomness = 90f;
    [SerializeField] private bool useUnscaledTime = true;

    private RectTransform _rectTransform;
    private Vector2 _originalAnchoredPos;

    private void Awake()
    {
        _rectTransform = GetComponent<RectTransform>();
        _originalAnchoredPos = _rectTransform.anchoredPosition;
    }

    public void Play()
    {
        _rectTransform.DOKill();
        _rectTransform.anchoredPosition = _originalAnchoredPos;
        _rectTransform.DOShakeAnchorPos(duration, strength, vibrato, randomness)
                    .SetUpdate(useUnscaledTime);
    }
}
