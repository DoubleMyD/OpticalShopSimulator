using System;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Stations.SnellenTest.Data;
using OpticalShop.Adapters.Audio;
using OpticalShop.Adapters.Composition;
using OpticalShop.Application.Ports;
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
                onCancelMinigame.RegisterListener(OnCancelMinigame);
                onPlayerScrollWheelInput.RegisterListener(ProcessScrollInput);
            }
            else
            {
                onCancelMinigame.UnregisterListener(OnCancelMinigame);
                onPlayerScrollWheelInput.UnregisterListener(ProcessScrollInput);
            }

            _isActive = active;
            _scrollAccumulator = 0f;
        }

        private void ProcessScrollInput(Vector2 value)
        {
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

        private void TriggerDetent(int direction)
        {
            // 1. Play mechanical detent click (06: SoundCueId, pitch trick dropped)
            GameCompositionRoot.Instance?.AudioPort.PlayCue(SoundCueId.AxisDialDetent, detentClickVolume);

            // 2. Charge attentional patience cost
            if (_targetPatience != null && _config != null && _config.patienceCostPerClick > 0f)
            {
                _targetPatience.ModifyPatience(-_config.patienceCostPerClick);
            }

            // 3. Notify step runner
            OnDetentScrolled?.Invoke(direction);
        }

        private void OnConfirmValue()
        {
            GameCompositionRoot.Instance?.AudioPort.PlayCue(SoundCueId.TrialLensInsert, stepConfirmVolume);

            OnConfirmPressed?.Invoke();
            return;
        }

        private void OnCancelMinigame()
        {
            GameCompositionRoot.Instance?.AudioPort.PlayCue(SoundCueId.GraffitiSpray, examCancelVolume);
            OnCancelPressed?.Invoke();
        }

        private void OnDestroy()
        {
            SetActive(false);
        }
    }
}
