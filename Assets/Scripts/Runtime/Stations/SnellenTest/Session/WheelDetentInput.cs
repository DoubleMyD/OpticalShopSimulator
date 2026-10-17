using System;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Stations.SnellenTest.Data;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Blocks.Gameplay.Stations.SnellenTest
{
    /// <summary>
    /// Processes mouse wheel input into discrete quantized clicks (detents),
    /// plays mechanical audio feedback, applies per-click attention cost to customer patience,
    /// and handles step confirmation [E] and cancellation [RMB/Esc].
    /// </summary>
    public class WheelDetentInput : MonoBehaviour
    {
        public event Action<int> OnDetentScrolled;
        public event Action OnConfirmPressed;
        public event Action OnCancelPressed;

        [SerializeField] private GameEvent onConfirmValue;
        [SerializeField] private GameEvent onCancelMinigame;
        [SerializeField] private Vector2Event onPlayerScrollWheelInput;

        private SnellenTestConfig _config;
        private CustomerPatience _targetPatience;
        private bool _isActive;

        private float _scrollAccumulator = 0f;

        [Header("Configuration")]
        [SerializeField] private float SCROLL_SENSITIVITY_THRESHOLD = 0.5f;
        [SerializeField] private float detentClickVolume = 0.5f;
        [SerializeField] private float stepConfirmVolume = 0.9f;
        [SerializeField] private float examCancelVolume = 0.8f;

        public void Initialize(SnellenTestConfig config, CustomerPatience patience)
        {
            _config = config;
            _targetPatience = patience;
            _scrollAccumulator = 0f;
            SetActive(true);
        }

        public void SetActive(bool active)
        {
            if (active)
            {
                onConfirmValue.RegisterListener(OnConfirmValue);
                onCancelMinigame.RegisterListener(OnCancelMinigame);
                onPlayerScrollWheelInput.RegisterListener(ProcessScrollInput);
            }
            else
            {
                onConfirmValue.UnregisterListener(OnConfirmValue);
                onCancelMinigame.UnregisterListener(OnCancelMinigame);
                onPlayerScrollWheelInput.UnregisterListener(ProcessScrollInput);
            }

            _isActive = active;
            _scrollAccumulator = 0f;
        }

        private void ProcessScrollInput(Vector2 value)
        {
            Debug.Log("[WheelDetentInput] WheelScrolled " + value.y);
            float rawScroll = value.y;
            if (Mathf.Abs(rawScroll) < 0.01f) return;

            // Handle both normalized (-1..1) and raw (-120..120) scroll values from different OS/mice
            float effectiveScroll = Mathf.Abs(rawScroll) >= 10f ? rawScroll / 120f : rawScroll;
            _scrollAccumulator += effectiveScroll;

            while (Mathf.Abs(_scrollAccumulator) >= SCROLL_SENSITIVITY_THRESHOLD)
            {
                int direction = _scrollAccumulator > 0f ? 1 : -1;
                _scrollAccumulator -= direction * SCROLL_SENSITIVITY_THRESHOLD;

                TriggerDetent(direction);
            }
        }

        private static AudioClip _proceduralClick;

        private void TriggerDetent(int direction)
        {
            // 1. Play mechanical click sound (config clip or procedural fallback)
            if (_config.soundDef_detentClick != null)
            {
                CoreDirector.RequestAudio(_config.soundDef_detentClick).Play();
                Debug.Log("[WheelDetentInput] TriggerDetent " + direction);
            }
            else
            {
                Debug.Log("[WheelDetentInput] Procedural Detent Click");
                PlayProceduralDetentClick(direction);
            }

            // 2. Charge attentional patience cost
            if (_targetPatience != null && _config != null && _config.patienceCostPerClick > 0f)
            {
                _targetPatience.ModifyPatience(-_config.patienceCostPerClick);
            }

            // 3. Notify step runner
            OnDetentScrolled?.Invoke(direction);
        }

        private void PlayProceduralDetentClick(int direction)
        {
            if (_proceduralClick == null)
            {
                int sampleRate = 44100;
                int samples = (int)(sampleRate * 0.012f); // 12ms crisp click
                float[] data = new float[samples];
                for (int i = 0; i < samples; i++)
                {
                    float t = (float)i / sampleRate;
                    float env = Mathf.Exp(-t * 350f);
                    data[i] = (Mathf.Sin(2f * Mathf.PI * 1800f * t) * 0.6f + (UnityEngine.Random.value * 2f - 1f) * 0.4f) * env;
                }
                _proceduralClick = AudioClip.Create("ProceduralDetentTick", samples, 1, sampleRate, false);
                _proceduralClick.SetData(data, 0);
            }
            _config.soundDef_detentClick.clips[0] = _proceduralClick;
            _config.soundDef_detentClick.basePitchInCents = direction > 0 ? 105 : 95;
            CoreDirector.RequestAudio(_config.soundDef_detentClick).Play(detentClickVolume);
        }

        private void OnConfirmValue()
        {
            CoreDirector.RequestAudio(_config.soundDef_stepConfirm).Play(stepConfirmVolume);

            OnConfirmPressed?.Invoke();
            return;
        }

        private void OnCancelMinigame()
        {
            if (_config != null && _config.soundDef_examCancel != null)
            {
                CoreDirector.RequestAudio(_config.soundDef_examCancel).Play(examCancelVolume);
            }
            OnCancelPressed?.Invoke();
        }

        private void OnDestroy()
        {
            SetActive(false);
        }
    }
}
