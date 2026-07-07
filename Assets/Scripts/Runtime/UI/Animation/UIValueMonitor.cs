using UnityEngine;
using UnityEngine.Events;

public class UIValueMonitor : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("The starting value. Use this to prevent 'fake' animations when the game first loads (e.g., set to 6 if starting with full health).")]
    [SerializeField] private int initialValue = 0;
    
    [Tooltip("Enable this for individual icons (like hearts) that should only react when the total value is within a specific range.")]
    [SerializeField] private bool useRange = false;
    [SerializeField] private int rangeMin = 0;
    [SerializeField] private int rangeMax = 100;
    
    [Tooltip("Enable to trigger a one-shot event when a specific limit is crossed. Example: Play a 'Heart Break' sound only when HP hits 0.")]
    [SerializeField] private bool useThreshold = false;
    [Tooltip("The value that triggers OnThresholdMet. Example: set to 0 to trigger a 'Danger' red flash when health is gone.")]
    [SerializeField] private int threshold = 0;
    
    [Tooltip("If true, the 'OnChanged' event will fire immediately on Start. Usually keep this FALSE for UI elements to avoid animations during loading screens.")]
    [SerializeField] private bool triggerOnInitialization = false;

    [Header("Events")]
    [Tooltip("Fired when the value increases. Use for 'Gain Dust' or 'Heal' green pulses.")]
    public UnityEvent OnIncreased;
    
    [Tooltip("Fired when the value decreases. Use for 'Take Damage' shakes or red flashes.")]
    public UnityEvent OnDecreased;
    
    [Tooltip("Fired once when the value drops to or below the threshold. Perfect for unique 'Death' or 'Broken' effects.")]
    public UnityEvent OnThresholdMet;
    
    [Tooltip("Fired on every single change. Use for generic 'Click' sounds or updating sub-text.")]
    public UnityEvent OnChanged;
    
    [Tooltip("Fired on every change and passes the new value as int. IMPORTANT: Use this to chain into UIEffectCountText.ReceiveValue or any other component that needs the actual number, not just a signal.")]
    public UnityEngine.Events.UnityEvent<int> OnChangedWithValue;

    private int _lastValue;
    private bool _hasBeenInitialized = false;

    private void Start()
    {
        if (!_hasBeenInitialized)
        {
            _lastValue = initialValue;
            _hasBeenInitialized = true;
            if (triggerOnInitialization) OnChanged?.Invoke();
        }
    }

    public void ReceiveValue(int newValue)
    {
        if(!gameObject.activeSelf) return;

        if (!_hasBeenInitialized)
        {
            _lastValue = newValue;
            _hasBeenInitialized = true;
            if (!triggerOnInitialization) return;
        }

        if (newValue == _lastValue) return;

        // Range Filter: Only process if the value is within our active zone
        if (useRange && (newValue < rangeMin || newValue > rangeMax) && (_lastValue < rangeMin || _lastValue > rangeMax))
        {
            _lastValue = newValue;
            return;
        }

        int delta = newValue - _lastValue;
        OnChanged?.Invoke();
        OnChangedWithValue?.Invoke(newValue);

        if (delta > 0)
            OnIncreased?.Invoke();
        else
            OnDecreased?.Invoke();

        // Threshold logic: fired if we were above and now we are at or below
        if (useThreshold && newValue <= threshold && _lastValue > threshold)
        {
            OnThresholdMet?.Invoke();
        }

        _lastValue = newValue;
    }

    public void SetInitialValue(int value)
    {
        _lastValue = value;
        _hasBeenInitialized = true;
    }
}
