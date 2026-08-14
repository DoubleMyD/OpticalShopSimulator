using UnityEngine;

public class ClockController : MonoBehaviour
{
    [Header("Hand References")]
    [SerializeField] private Transform _hourHand;
    [SerializeField] private Transform _minuteHand;
    [SerializeField] private Transform _secondHand;

    [Header("Activation Toggles")]
    [SerializeField] private bool _showHourHand = true;
    [SerializeField] private bool _showMinuteHand = true;
    [SerializeField] private bool _showSecondHand = true;

    [Header("Time Range Settings")]
    [Tooltip("Start hour on the clock face (e.g., 7 for 07:00).")]
    [SerializeField] private float _startHour = 7f;

    [Tooltip("End hour on the clock face where infinity/max phase rests (e.g., 21 for 21:00).")]
    [SerializeField] private float _endHour = 21f;

    private void Start()
    {
        // Apply initial visibility based on booleans
        if (_hourHand != null) _hourHand.gameObject.SetActive(_showHourHand);
        if (_minuteHand != null) _minuteHand.gameObject.SetActive(_showMinuteHand);
        if (_secondHand != null) _secondHand.gameObject.SetActive(_showSecondHand);
    }

    /// <summary>
    /// Updates the clock hands based on a normalized day progress from 0.0 (start) to 1.0 (end).
    /// </summary>
    /// <param name="dayProgress">Progress value between 0 and 1.</param>
    public void SetTimeProgress(float dayProgress)
    {
        dayProgress = Mathf.Clamp01(dayProgress);

        // Map progress across the configured hour span (e.g., 7 to 21)
        float currentHour = Mathf.Lerp(_startHour, _endHour, dayProgress);

        UpdateHandRotations(currentHour);
    }

    /// <summary>
    /// Directly sets the clock to a specific hour (useful for resting at max/infinity time).
    /// </summary>
    public void SetHour(float targetHour)
    {
        UpdateHandRotations(targetHour);
    }

    private void UpdateHandRotations(float totalHours)
    {
        if (float.IsNaN(totalHours) || float.IsInfinity(totalHours)) return;

        // Calculate rotations assuming standard 12-hour or 24-hour clock visual layout.
        // For a standard 12-hour clock face mapping 7 to 21:
        float hourNormalized = (totalHours % 12f) / 12f;
        float minuteNormalized = (totalHours % 1.0f);
        float secondNormalized = (totalHours * 60f) % 1.0f;

        if (_showHourHand && _hourHand != null)
        {
            float hourAngle = hourNormalized * 360f;
            _hourHand.localRotation = Quaternion.Euler(hourAngle, 0f, 0f);
        }

        if (_showMinuteHand && _minuteHand != null)
        {
            float minuteAngle = minuteNormalized * 360f;
            _minuteHand.localRotation = Quaternion.Euler(minuteAngle, 0f, 0f);
        }

        if (_showSecondHand && _secondHand != null)
        {
            float secondAngle = secondNormalized * 360f;
            _secondHand.localRotation = Quaternion.Euler(secondAngle, 0f, 0f);
        }
    }
}