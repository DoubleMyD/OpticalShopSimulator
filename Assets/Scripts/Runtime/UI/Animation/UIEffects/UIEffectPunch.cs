using UnityEngine;
using DG.Tweening;

/*
 * UIEffectPunch:
 * Adds a 'thump' or 'heartbeat' scaling animation to an object.
 * 
 * HOW TO USE:
 * 1. Attach to any UI element.
 * 2. Call Play() via a Button, UIValueMonitor, or other event.
 * 
 * BEST FOR: Gaining currency, clicking buttons, or small health alerts.
 */
public class UIEffectPunch : MonoBehaviour
{
    [SerializeField] private Vector3 punchAmount = new Vector3(0.2f, 0.2f, 0.2f);
    [SerializeField] private float duration = 0.3f;
    [SerializeField] private int vibrato = 10;
    [SerializeField] private float elasticity = 1f;
    [SerializeField] private bool useUnscaledTime = true;

    public void Play()
    {
        transform.DOKill();
        transform.localScale = Vector3.one;
        transform.DOPunchScale(punchAmount, duration, vibrato, elasticity).SetUpdate(useUnscaledTime);
    }
}
