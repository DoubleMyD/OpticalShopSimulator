using UnityEngine;
using DG.Tweening;

/*
 * UIEffectTween:
 * A flexible decorator for moving, scaling, or rotating UI elements.
 * * HOW TO USE:
 * 1. Attach to any UI element.
 * 2. Select the TweenType (Move, Scale, or Rotate).
 * 3. Call PlayForward() for show/hover-on or PlayBackwards() for hide/hover-off.
 * * BEST FOR: Hover effects, sliding side-panels, or appearing icons.
 */
public class UIEffectTween : MonoBehaviour
{
    public enum TweenType { Move, Scale, Rotate }

    [Header("Settings")]
    [SerializeField] private TweenType type = TweenType.Scale;
    [SerializeField] private Vector3 startValue;
    [SerializeField] private Vector3 endValue = Vector3.one;
    [SerializeField] private float duration = 0.3f;
    [SerializeField] private Ease easeType = Ease.OutQuad;
    [SerializeField] private bool useUnscaledTime = true;

    private RectTransform _rectTransform;

    private void Awake()
    {
        _rectTransform = GetComponent<RectTransform>();
    }

    public void PlayForward() => RunTween(endValue);
    public void PlayBackwards() => RunTween(startValue);

    private void RunTween(Vector3 target)
    {
        transform.DOKill();

        switch (type)
        {
            case TweenType.Move:
                _rectTransform.DOAnchorPos(target, duration).SetEase(easeType).SetUpdate(useUnscaledTime);
                break;
            case TweenType.Scale:
                transform.DOScale(target, duration).SetEase(easeType).SetUpdate(useUnscaledTime);
                break;
            case TweenType.Rotate:
                transform.DOLocalRotate(target, duration).SetEase(easeType).SetUpdate(useUnscaledTime);
                break;
        }
    }

    // Helper to snap to start immediately
    public void ResetToStart()
    {
        transform.DOKill();
        ApplyValue(startValue);
    }

    private void ApplyValue(Vector3 value)
    {
        if (type == TweenType.Move) _rectTransform.anchoredPosition = value;
        else if (type == TweenType.Scale) transform.localScale = value;
        else if (type == TweenType.Rotate) transform.localRotation = Quaternion.Euler(value);
    }
}