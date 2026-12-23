using System;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.DayCycle;

namespace OpticalShop.Application.UI
{
    /// <summary>
    /// Presenter driving the in-game First-Person HUD.
    /// Bridges domain state changes (day/phase timers, cash balance, XP progress)
    /// into passive UI Toolkit view updates without tight coupling.
    /// </summary>
    public class FpsHudPresenter
    {
        private readonly IFpsHudView _view;
        private readonly IDayCycleRepository _dayCycleRepository;
        private readonly IWalletRepository _walletRepository;
        private readonly IReputationRepository _reputationRepository;
        private readonly IRivalShopRepository _rivalRepository;
        private readonly Func<bool> _isEarlyCloseEligibleProvider;

        private string _currentObjective = UiStringKeys.HudDefaultMorningObjective;
        private bool _isEarlyCloseEligible;

        public FpsHudPresenter(
            IFpsHudView view,
            IDayCycleRepository dayCycleRepository,
            IWalletRepository walletRepository,
            IReputationRepository reputationRepository,
            IRivalShopRepository rivalRepository = null,
            Func<bool> isEarlyCloseEligibleProvider = null)
        {
            _view = view ?? throw new ArgumentNullException(nameof(view));
            _dayCycleRepository = dayCycleRepository;
            _walletRepository = walletRepository;
            _reputationRepository = reputationRepository;
            _rivalRepository = rivalRepository;
            _isEarlyCloseEligibleProvider = isEarlyCloseEligibleProvider;
        }

        public void SetEarlyCloseEligible(bool eligible)
        {
            _isEarlyCloseEligible = eligible;
            RefreshView();
        }

        public void SetObjective(string objectiveText)
        {
            _currentObjective = objectiveText;
            RefreshView();
        }

        public void SetInteractionPrompt(bool visible, string text = "")
        {
            _view.SetInteractionPrompt(visible, text);
        }

        public void RefreshView()
        {
            var dayCycle = _dayCycleRepository.GetDayCycle();
            var wallet = _walletRepository.GetWallet();
            var rep = _reputationRepository.GetReputationEngine();
            var rival = _rivalRepository?.GetRivalShop();

            // Format clock string
            string clockStr;
            if (dayCycle.CurrentPhase == DayPhase.Morning)
            {
                clockStr = UiStringKeys.HudPhaseMorning;
            }
            else if (dayCycle.CurrentPhase == DayPhase.Night)
            {
                clockStr = UiStringKeys.HudPhaseNight;
            }
            else
            {
                int totalSec = (int)Math.Max(0f, dayCycle.OperationalTimerRemaining);
                int mm = totalSec / 60;
                int ss = totalSec % 60;
                clockStr = string.Format(UiStringKeys.HudPhaseOpenFormat, mm, ss);
            }

            var vm = new FpsHudViewModel
            {
                ReputationLevel = rep.CurrentLevel,
                LevelTitle = rep.CurrentLevelInfo.Title,
                CurrentXP = rep.CurrentXP,
                NextLevelXP = rep.XPForNextLevel,
                NormalizedXPProgress = rep.NormalizedLevelProgress,
                PhaseText = dayCycle.CurrentPhase.ToString().ToUpperInvariant(),
                ClockText = clockStr,
                CashBalance = wallet.Balance,
                OutstandingCreditDebt = wallet.OutstandingCreditDebt,
                ObjectiveText = _currentObjective,
                IsGraceWindowWarningActive = dayCycle.IsGraceWindowActive,
                HasGraffitiWarningActive = rival?.Attacks.HasGraffiti ?? false,
                HasBouncerWarningActive = rival?.Attacks.HasRivalBouncer ?? false,
                IsEarlyClosePromptVisible = dayCycle.IsOpen && !dayCycle.IsPaused && (_isEarlyCloseEligibleProvider != null ? _isEarlyCloseEligibleProvider() : _isEarlyCloseEligible),
                IsPaused = dayCycle.IsPaused
            };

            _view.Render(vm);

            if (dayCycle.IsGraceWindowActive)
            {
                _view.SetGraceWarning(true, dayCycle.ClosingGraceTimerRemaining);
            }
            else
            {
                _view.SetGraceWarning(false, 0f);
            }
        }
    }
}
