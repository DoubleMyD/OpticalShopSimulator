using System.Collections;
using OpticalShop.Adapters.Composition;
using OpticalShop.Domain.Economy;
using UnityEngine;

namespace Blocks.Gameplay.Core
{
    /// <summary>
    /// MVP Presenter: subscribes to wallet/reputation domain events on the bus (wayfinder 09) and
    /// cursor interaction events, drives the View. Attach to a persistent manager GameObject
    /// (e.g. GameManager). No ScriptableObject wiring needed for economy.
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
            var gcr = GameCompositionRoot.Instance;
            int frames = 0;
            while (gcr == null && frames < 60)
            {
                yield return null;
                gcr = GameCompositionRoot.Instance;
                frames++;
            }

            if (gcr == null)
            {
                Debug.LogError("[GameHUDPresenter] LateInitialize: GameCompositionRoot never appeared!");
                yield break;
            }

            SubscribeToEconomy(gcr);
            m_Initialized = true;
        }

        private void UnsubscribeFromEconomy()
        {
            var gcr = GameCompositionRoot.Instance;
            if (gcr?.EventBus == null) return;

            gcr.EventBus.Unsubscribe<WalletBalanceChangedDomainEvent>(OnMoneyChanged);
            gcr.EventBus.Unsubscribe<ReputationChangedDomainEvent>(OnRepChanged);
        }

        private void SubscribeToEconomy(GameCompositionRoot gcr)
        {
            gcr.EventBus.Subscribe<WalletBalanceChangedDomainEvent>(OnMoneyChanged);
            gcr.EventBus.Subscribe<ReputationChangedDomainEvent>(OnRepChanged);

            // Initial values from repos
            m_CurrentMoney = (float)gcr.WalletRepository.GetWallet().Balance;
            hudView?.SetMoney(new MoneyData(m_CurrentMoney));
            hudView?.SetRepData(ToRepData(gcr.ReputationRepository.GetReputationEngine()));
        }

        private void OnDestroy()
        {
            UnsubscribeFromEconomy();
        }

        #endregion

        #region Event Handlers

        private void OnRepChanged(ReputationChangedDomainEvent evt)
        {
            var engine = GameCompositionRoot.Instance?.ReputationRepository?.GetReputationEngine();
            if (engine != null && hudView != null)
                hudView.SetRepData(ToRepData(engine));
        }

        private static RepData ToRepData(ReputationEngine engine) =>
            new RepData(engine.CurrentLevel, engine.CurrentXP, engine.XPForNextLevel, engine.NormalizedLevelProgress);

        private void OnMoneyChanged(WalletBalanceChangedDomainEvent evt)
        {
            if (Mathf.Approximately(m_CurrentMoney, (float)evt.NewBalance)) return;
            m_CurrentMoney = (float)evt.NewBalance;
            hudView.SetMoney(new MoneyData(m_CurrentMoney));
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
