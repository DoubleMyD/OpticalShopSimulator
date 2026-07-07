using UnityEngine;
using TMPro;
using DG.Tweening;

/*
 * UIEffectCountText:
 * Smoothly animates a number increasing or decreasing (e.g., counting from 100 up to 150).
 * 
 * HOW TO USE:
 * 1. Attach to a TextMeshProUGUI element.
 * 2. Link your View's event (e.g., OnDustChanged) directly to ReceiveValue(int).
 * 
 * BEST FOR: Dust/Currency counters, score displays, or health numbers.
 */
public class UIEffectCountText : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI textElement;
    [SerializeField] private float duration = 0.5f;
    [SerializeField] private string prefix = "";
    [SerializeField] private string suffix = "";

    private int _currentDisplayedValue;

    private void Awake()
    {
        if (textElement == null) textElement = GetComponent<TextMeshProUGUI>();
        
        // Try to initialize with current text value
        if (textElement != null && int.TryParse(textElement.text, out int val))
        {
            _currentDisplayedValue = val;
        }
    }

    public void ReceiveValue(int newValue)
    {
        DOTween.To(() => _currentDisplayedValue, x => 
        {
            _currentDisplayedValue = x;
            UpdateText();
        }, newValue, duration).SetUpdate(true);
    }

    private void UpdateText()
    {
        if (textElement != null)
            textElement.text = $"{prefix}{_currentDisplayedValue}{suffix}";
    }
}
