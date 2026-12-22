using System;
using System.Collections.Generic;

namespace OpticalShop.Application.UI
{
    /// <summary>
    /// Pure C# MVP presenter driving the dedicated Pause Menu overlay (UI-002 / UI-006).
    /// Coordinates Pause panel, Settings handoff, Pause &gt; Help tips catalog, SkipGuidedPrompts toggle,
    /// and Quit Confirmation with LIFO [Esc] handling.
    /// </summary>
    public class PauseMenuPresenter
    {
        private readonly IPauseMenuView _view;
        private readonly Action _onResumeRequested;
        private readonly Action _onOpenSettingsRequested;
        private readonly Action _onQuitConfirmed;
        private readonly Func<bool> _getSkipGuidedPrompts;
        private readonly Action<bool> _setSkipGuidedPrompts;
        private readonly Func<IReadOnlyList<HelpTipEntryViewModel>> _getHelpTips;

        public bool IsVisible { get; private set; }
        public bool IsQuitConfirmationVisible { get; private set; }
        public bool IsHelpOpen { get; private set; }
        public bool IsSettingsOpen { get; private set; }
        public PauseMenuViewModel CurrentViewModel { get; private set; }

        public PauseMenuPresenter(
            IPauseMenuView view,
            Action onResumeRequested,
            Action onQuitConfirmed,
            Action onOpenSettingsRequested = null,
            Func<bool> getSkipGuidedPrompts = null,
            Action<bool> setSkipGuidedPrompts = null,
            Func<IReadOnlyList<HelpTipEntryViewModel>> getHelpTips = null)
        {
            _view = view ?? throw new ArgumentNullException(nameof(view));
            _onResumeRequested = onResumeRequested;
            _onQuitConfirmed = onQuitConfirmed;
            _onOpenSettingsRequested = onOpenSettingsRequested;
            _getSkipGuidedPrompts = getSkipGuidedPrompts;
            _setSkipGuidedPrompts = setSkipGuidedPrompts;
            _getHelpTips = getHelpTips;

            PushViewModel();
        }

        public void SetVisible(bool visible)
        {
            IsVisible = visible;
            IsQuitConfirmationVisible = false;
            IsHelpOpen = false;
            if (!visible)
            {
                IsSettingsOpen = false;
            }

            PushViewModel();
        }

        public void RequestResume()
        {
            if (!IsVisible)
                return;

            IsQuitConfirmationVisible = false;
            IsHelpOpen = false;
            IsSettingsOpen = false;
            _onResumeRequested?.Invoke();
        }

        public void RequestOpenSettings()
        {
            if (!IsVisible || _onOpenSettingsRequested == null)
                return;

            IsQuitConfirmationVisible = false;
            IsHelpOpen = false;
            IsSettingsOpen = true;
            PushViewModel();
            _onOpenSettingsRequested.Invoke();
        }

        public void NotifySettingsClosed()
        {
            if (!IsSettingsOpen)
                return;

            IsSettingsOpen = false;
            PushViewModel();
        }

        public void RequestOpenHelp()
        {
            if (!IsVisible || IsSettingsOpen)
                return;

            IsQuitConfirmationVisible = false;
            IsHelpOpen = true;
            PushViewModel();
        }

        public void CloseHelp()
        {
            if (!IsHelpOpen)
                return;

            IsHelpOpen = false;
            PushViewModel();
        }

        public void SetSkipGuidedPrompts(bool skip)
        {
            _setSkipGuidedPrompts?.Invoke(skip);
            PushViewModel();
        }

        public void ShowQuitConfirmation()
        {
            if (!IsVisible || IsSettingsOpen)
                return;

            IsHelpOpen = false;
            IsQuitConfirmationVisible = true;
            PushViewModel();
        }

        public void CancelQuitConfirmation()
        {
            if (!IsQuitConfirmationVisible)
                return;

            IsQuitConfirmationVisible = false;
            PushViewModel();
        }

        public void ConfirmQuitWithoutSaving()
        {
            IsQuitConfirmationVisible = false;
            IsHelpOpen = false;
            IsSettingsOpen = false;
            IsVisible = false;
            PushViewModel();
            _onQuitConfirmed?.Invoke();
        }

        public bool HandleEscape()
        {
            if (!IsVisible)
                return false;

            if (IsSettingsOpen)
                return false;

            if (IsHelpOpen)
            {
                CloseHelp();
                return true;
            }

            if (IsQuitConfirmationVisible)
            {
                CancelQuitConfirmation();
                return true;
            }

            RequestResume();
            return true;
        }

        private void PushViewModel()
        {
            IReadOnlyList<HelpTipEntryViewModel> sourceTips = _getHelpTips != null
                ? _getHelpTips()
                : OnboardingTipCatalog.BuildHelpEntries(null);

            var helpTips = sourceTips != null
                ? new List<HelpTipEntryViewModel>(sourceTips)
                : new List<HelpTipEntryViewModel>();

            CurrentViewModel = new PauseMenuViewModel
            {
                IsOverlayVisible = IsVisible && !IsSettingsOpen,
                IsMainPanelVisible = IsVisible && !IsSettingsOpen && !IsQuitConfirmationVisible && !IsHelpOpen,
                IsQuitConfirmationVisible = IsVisible && !IsSettingsOpen && IsQuitConfirmationVisible,
                IsHelpPanelVisible = IsVisible && !IsSettingsOpen && IsHelpOpen,
                IsSettingsOpen = IsSettingsOpen,
                SkipGuidedPrompts = _getSkipGuidedPrompts != null && _getSkipGuidedPrompts(),
                IsSettingsButtonEnabled = _onOpenSettingsRequested != null,
                IsHelpButtonEnabled = true,
                HelpTips = helpTips
            };

            _view.Render(CurrentViewModel);
        }
    }
}