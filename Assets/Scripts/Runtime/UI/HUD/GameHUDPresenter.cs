using UnityEngine;

namespace Blocks.Gameplay.Core
{
    /// <summary>
    /// MVP Presenter: subscribes to EconomyManager events and cursor interaction events, drives the View.
    /// Attach to a persistent manager GameObject (e.g. GameManager). No ScriptableObject wiring needed for economy.
    /// Wire only cursor StringEvent/GameEvent in Inspector from InteractionAddon.
    /// </summary>
    public class GameHUDPresenter : MonoBehaviour
    {
        [Header("Cursor Events (from InteractionAddon)")]
        [Tooltip("Raised when an interactable gains focus. Passes the prompt text.")]
        [SerializeField] private StringEvent onCursorFocusEnter;

        [Tooltip("Raised when focus is lost or moves away.")]
        [SerializeField] private GameEvent onCursorFocusExit;

        [Header("Presenter State")]
        [Tooltip("Reference to the GameHUDView component (auto-finds sibling GameHUDView).")]
        [SerializeField] private GameHUDView hudView;

        private float m_CurrentMoney = 0f;
        private bool m_IsPromptVisible = false;

        #region Unity Lifecycle

        public void Awake()
        {
            if (hudView == null)
                hudView = GetComponent<GameHUDView>();

            if (hudView == null)
                Debug.LogError("[GameHUDPresenter] No GameHUDView found.", gameObject);

            // Subscribe to economy events via EconomyManager singleton.
            var economy = EconomyManager.Instance;
            if (economy != null)
            {
                economy.OnWalletChanged += OnMoneyChanged;
                economy.OnRepChanged += OnRepChanged;

                // Populate initial values from current economy state.
                OnMoneyChanged(economy.WalletBalance);
                OnRepChanged(economy.GetCurrentRepData());
            }

            // Subscribe to cursor events.
            onCursorFocusEnter?.RegisterListener(OnCursorFocusEnter);
            onCursorFocusExit?.RegisterListener(OnCursorFocusExit);
        }

        public void OnDestroy()
        {
            var economy = EconomyManager.Instance;
            if (economy != null)
            {
                economy.OnWalletChanged -= OnMoneyChanged;
                economy.OnRepChanged -= OnRepChanged;
            }

            onCursorFocusEnter?.UnregisterListener(OnCursorFocusEnter);
            onCursorFocusExit?.UnregisterListener(OnCursorFocusExit);
        }

        #endregion

        #region Event Handlers

        private void OnRepChanged(RepData data) => hudView.SetRepData(data);

        private void OnMoneyChanged(float moneyAmount)
        {
            if (Mathf.Approximately(m_CurrentMoney, moneyAmount)) return;
            m_CurrentMoney = moneyAmount;
            hudView.SetMoney(new MoneyData(moneyAmount));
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
