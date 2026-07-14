using UnityEngine;

namespace Blocks.Gameplay.Core
{
    /// <summary>
    /// MVP Presenter: subscribes to economy events and cursor interaction events, drives the View.
    /// Attach to a persistent manager GameObject (e.g. GameManager). Wire event assets in Inspector.
    /// </summary>
    public class GameHUDPresenter : MonoBehaviour
    {
        [Header("Event Assets")]
        [Tooltip("Raised by the economy system when reputation changes.")]
        [SerializeField] private RepDataEvent onRepChanged;

        [Tooltip("Raised by the economy system when wallet changes.")]
        [SerializeField] private MoneyDataEvent onMoneyChanged;

        [Tooltip("Raised by InteractionAddon.OnFocusEnter with prompt text.")]
        [SerializeField] private StringEvent onCursorFocusEnter;

        [Tooltip("Raised by InteractionAddon.OnFocusExit when focus is lost or moves away.")]
        [SerializeField] private GameEvent onCursorFocusExit;

        [Header("Presenter State")]
        [Tooltip("Reference to the GameHUDView component (auto-finds sibling GameHUDView).")]
        [SerializeField] private GameHUDView hudView;

        private float m_CurrentMoney = 0f;
        private bool m_IsPromptVisible = false;

        #region Unity Lifecycle

        public void Awake()
        {
            // Auto-find GameHUDView on same or child GameObject.
            if (hudView == null)
                hudView = GetComponent<GameHUDView>();

            if (hudView == null)
                Debug.LogError("[GameHUDPresenter] No GameHUDView found. Attach to same GameObject or wire in Inspector.", gameObject);

            // Register event listeners.
            onRepChanged?.RegisterListener(OnRepChanged);
            onMoneyChanged?.RegisterListener(OnMoneyChanged);
            onCursorFocusEnter?.RegisterListener(OnCursorFocusEnter);
            onCursorFocusExit?.RegisterListener(OnCursorFocusExit);
        }

        public void OnDestroy()
        {
            onRepChanged?.UnregisterListener(OnRepChanged);
            onMoneyChanged?.UnregisterListener(OnMoneyChanged);
            onCursorFocusEnter?.UnregisterListener(OnCursorFocusEnter);
            onCursorFocusExit?.UnregisterListener(OnCursorFocusExit);
        }

        #endregion

        #region Event Handlers

        private void OnRepChanged(RepData data)
        {
            hudView.SetRepData(data);
        }

        private void OnMoneyChanged(MoneyData data)
        {
            // Avoid redundant UI updates for no-op changes.
            if (Mathf.Approximately(m_CurrentMoney, data.amount)) return;
            m_CurrentMoney = data.amount;
            hudView.SetMoney(data);
        }

        private void OnCursorFocusEnter(string promptText)
        {
            if (m_IsPromptVisible) return;
            m_IsPromptVisible = true;
            hudView.ShowCursorPrompt(promptText);
        }

        private void OnCursorFocusExit()
        {
            if (!m_IsPromptVisible) return;
            m_IsPromptVisible = false;
            hudView.HideCursorPrompt();
        }

        #endregion
    }
}
