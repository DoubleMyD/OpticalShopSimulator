using UnityEngine;
using System;
using DG.Tweening;

[RequireComponent(typeof(CanvasGroup))]
public class UIScreenTweenEffect : UIScreenEffectBase
{
    [Header("Fade Settings")]
    [SerializeField] private bool useFade = true;
    [SerializeField] private float enterFadeDuration = 0.3f;
    [SerializeField] private float exitFadeDuration = 0.3f;
    [SerializeField] private Ease fadeEase = Ease.Linear;

    [Header("Scale Settings")]
    [SerializeField] private bool useScale = true;
    [SerializeField] private Vector3 startScale = new Vector3(0.8f, 0.8f, 0.8f);
    [SerializeField] private float enterScaleDuration = 0.3f;
    [SerializeField] private float exitScaleDuration = 0.3f;
    [SerializeField] private Vector3 endScale = Vector3.one;

    [SerializeField] private Ease scaleEase = Ease.OutBack;

    private CanvasGroup canvasGroup;

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
    }

    public override void PlayShowEffect(Action onComplete)
    {
        transform.DOKill();

        if (useFade && canvasGroup != null)
        {
            canvasGroup.alpha = 0;
            canvasGroup.DOFade(1, enterFadeDuration).SetEase(fadeEase).SetUpdate(true);
        }

        if (useScale)
        {
            transform.localScale = startScale;
            transform.DOScale(Vector3.one, enterScaleDuration)
                .SetEase(scaleEase)
                .SetUpdate(true)
                .OnComplete(() => onComplete?.Invoke());
        }
        else
        {
            onComplete?.Invoke();
        }
    }

    public override void PlayHideEffect(Action onComplete)
    {
        transform.DOKill();

        if (useFade && canvasGroup != null)
        {
            canvasGroup.DOFade(0, exitFadeDuration).SetEase(fadeEase).SetUpdate(true);
        }

        if (useScale)
        {
            transform.DOScale(endScale, exitScaleDuration)
                .SetEase(scaleEase)
                .SetUpdate(true)
                .OnComplete(() => onComplete?.Invoke());
        }
        else
        {
            onComplete?.Invoke();
        }
    }
}
