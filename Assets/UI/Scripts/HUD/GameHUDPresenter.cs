using System.Collections;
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

        [Header("Minigame Toggle Events")]
        [SerializeField] private GameEvent onSwitchToMinigameInputMap;
        [SerializeField] private GameEvent onSwitchToPlayerInputMap;

        private float m_CurrentMoney = 0f;
        private bool m_IsPromptVisible = false;

        #region Unity Lifecycle

        private bool m_Initialized = false;

        public void Awake()
        {
            if (hudView == null)
                hudView = GetComponent<GameHUDView>();
        }

        private void OnEnable()
        {
            onCursorFocusEnter?.RegisterListener(OnCursorFocusEnter);
            onCursorFocusExit?.RegisterListener(OnCursorFocusExit);
            onSwitchToMinigameInputMap?.RegisterListener(OnMinigameStarted);
            onSwitchToPlayerInputMap?.RegisterListener(OnMinigameEnded);

            if (!m_Initialized)
                StartCoroutine(LateInitialize());
        }

        private void OnDisable()
        {
            UnsubscribeFromEconomy();
            onCursorFocusEnter?.UnregisterListener(OnCursorFocusEnter);
            onCursorFocusExit?.UnregisterListener(OnCursorFocusExit);
            onSwitchToMinigameInputMap?.UnregisterListener(OnMinigameStarted);
            onSwitchToPlayerInputMap?.UnregisterListener(OnMinigameEnded);
        }

        private IEnumerator LateInitialize()
        {
            var economy = EconomyManager.Instance;
            int frames = 0;
            while (economy == null && frames < 60)
            {
                yield return null;
                economy = EconomyManager.Instance;
                frames++;
            }

            if (economy == null)
            {
                Debug.LogError("[GameHUDPresenter] LateInitialize: EconomyManager never appeared!");
                yield break;
            }

            SubscribeToEconomy(economy);
            m_Initialized = true;
        }

        private void UnsubscribeFromEconomy()
        {
            var economy = EconomyManager.Instance;
            if (economy != null)
            {
                economy.OnWalletChanged -= OnMoneyChanged;
                economy.OnRepChanged -= OnRepChanged;
            }
        }

        private void SubscribeToEconomy(EconomyManager economy)
        {
            economy.OnWalletChanged += OnMoneyChanged;
            economy.OnRepChanged += OnRepChanged;

            OnMoneyChanged(economy.WalletBalance);
            OnRepChanged(economy.GetCurrentRepData());
        }

        private void OnDestroy()
        {
            UnsubscribeFromEconomy();
        }

        #endregion

        #region Event Handlers

        private void OnRepChanged(RepData data)
        {
            if (hudView != null)
                hudView.SetRepData(data);
        }

        private void OnMoneyChanged(float moneyAmount)
        {
            if (Mathf.Approximately(m_CurrentMoney, moneyAmount)) return;
            m_CurrentMoney = moneyAmount;
            hudView.SetMoney(new MoneyData(moneyAmount));
        }

        private void OnCursorFocusEnter(string promptText)
        {
            //if (m_IsPromptVisible) return;
            m_IsPromptVisible = true;
            hudView.ShowCursorPrompt(promptText);
        }

        private void OnCursorFocusExit()
        {
            if (!m_IsPromptVisible) return;
            m_IsPromptVisible = false;
            hudView.HideCursorPrompt();
        }

        private void OnMinigameStarted()
        {
            if (hudView != null)
            {
                hudView.HideCursorPointer();
                hudView.HideCursorPrompt();
            }
        }

        private void OnMinigameEnded()
        {
            if (hudView != null)
            {
                hudView.ShowCursorPointer();
            }
        }

        #endregion
    }
}
