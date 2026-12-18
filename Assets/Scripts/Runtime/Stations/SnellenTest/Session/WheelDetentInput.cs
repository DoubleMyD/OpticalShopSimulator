using System;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Stations.SnellenTest.Data;
using OpticalShop.Adapters.Composition;
using OpticalShop.Application.Ports;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Blocks.Gameplay.Stations.SnellenTest
{
    /// <summary>
    /// Processes mouse wheel input into discrete quantized clicks (detents),
    /// routes cancel/confirm events, applies optional per-click patience cost,
    /// and handles interactive step confirmation [E] and cancellation [RMB].
    /// [Esc] is reserved for UiFocusService / Pause Menu per GDD §14.2 & D24.
    /// </summary>
    public class WheelDetentInput : MonoBehaviour
    {
        public event Action<int> OnDetentScrolled;
        public event Action OnConfirmPressed;
        public event Action OnInteractiveConfirmPressed;
        public event Action OnCancelPressed;

        [SerializeField] private GameEvent onConfirmValue;
        [SerializeField] private GameEvent onCancelMinigame;
        [SerializeField] private Vector2Event onPlayerScrollWheelInput;

        private SnellenTestConfig _config;
        private CustomerPatience _targetPatience;
        private IAudioPort _audioPort;
        private bool _isActive;
        private int _activatedFrame = -1;

        private float _scrollAccumulator = 0f;

        [Header("Configuration")]
        [SerializeField] private float SCROLL_SENSITIVITY_THRESHOLD = 0.5f;
        [SerializeField] private float examCancelVolume = 0.8f;

        public void Initialize(SnellenTestConfig config, CustomerPatience patience, IAudioPort audioPort = null)
        {
            _config = config;
            _targetPatience = patience;
            _audioPort = audioPort;
            _scrollAccumulator = 0f;
            SetActive(true);
        }

        public void SetActive(bool active)
        {
            if (_isActive == active)
                return;

            if (active)
            {
                _activatedFrame = Time.frameCount;
                if (onConfirmValue != null)
                    onConfirmValue.RegisterListener(OnConfirmValue);
                if (onCancelMinigame != null)
                    onCancelMinigame.RegisterListener(OnCancelMinigame);
                if (onPlayerScrollWheelInput != null)
                    onPlayerScrollWheelInput.RegisterListener(ProcessScrollInput);
            }
            else
            {
                _activatedFrame = -1;
                if (onConfirmValue != null)
                    onConfirmValue.UnregisterListener(OnConfirmValue);
                if (onCancelMinigame != null)
                    onCancelMinigame.UnregisterListener(OnCancelMinigame);
                if (onPlayerScrollWheelInput != null)
                    onPlayerScrollWheelInput.UnregisterListener(ProcessScrollInput);
            }

            _isActive = active;
            _scrollAccumulator = 0f;
        }

        private void Update()
        {
            if (!_isActive || Time.frameCount <= _activatedFrame)
                return;

            if (GameCompositionRoot.Instance != null && GameCompositionRoot.Instance.IsPaused)
                return;

#if ENABLE_INPUT_SYSTEM
            var mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.wasPressedThisFrame)
            {
                TriggerCancel();
                return;
            }

            var kb = Keyboard.current;
            if (kb != null && kb.eKey.wasPressedThisFrame)
            {
                TriggerInteractiveConfirm();
            }
#endif
        }

        private void ProcessScrollInput(Vector2 value)
        {
            if (!_isActive)
                return;

            if (GameCompositionRoot.Instance != null && GameCompositionRoot.Instance.IsPaused)
                return;

            float rawScroll = value.y;
            if (Mathf.Abs(rawScroll) < 0.01f) return;

            float effectiveScroll = Mathf.Abs(rawScroll) >= 10f ? rawScroll / 120f : rawScroll;
            _scrollAccumulator += effectiveScroll;

            float threshold = SCROLL_SENSITIVITY_THRESHOLD > 0.01f ? SCROLL_SENSITIVITY_THRESHOLD : 0.5f;
            while (Mathf.Abs(_scrollAccumulator) >= threshold)
            {
                int direction = _scrollAccumulator > 0f ? 1 : -1;
                _scrollAccumulator -= direction * threshold;

                TriggerScroll(direction);
            }
        }

        public void TriggerScroll(int direction)
        {
            if (!_isActive || direction == 0)
                return;

            if (_targetPatience != null && _config != null && _config.patienceCostPerClick > 0f)
            {
                _targetPatience.ModifyPatience(-_config.patienceCostPerClick);
            }

            OnDetentScrolled?.Invoke(direction);
        }

        public void TriggerConfirm()
        {
            if (!_isActive)
                return;

            OnConfirmPressed?.Invoke();
        }

        public void TriggerInteractiveConfirm()
        {
            if (!_isActive)
                return;

            OnInteractiveConfirmPressed?.Invoke();
        }

        public void TriggerCancel()
        {
            if (!_isActive)
                return;

            ResolveAudioPort()?.PlayCue(SoundCueId.OccluderSlide, examCancelVolume);
            OnCancelPressed?.Invoke();
        }

        private void OnConfirmValue()
        {
            TriggerConfirm();
        }

        private void OnCancelMinigame()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
                return; // [Esc] opens Pause Menu via UiFocusService, never cancels the exam
#endif
            TriggerCancel();
        }

        private IAudioPort ResolveAudioPort()
        {
            return _audioPort ?? GameCompositionRoot.Instance?.AudioPort;
        }

        private void OnDestroy()
        {
            SetActive(false);
        }
    }
}