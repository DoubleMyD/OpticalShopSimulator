using System;

namespace OpticalShop.Application.UI
{
    /// <summary>
    /// Pure C# MVP presenter driving the dedicated Pause Menu overlay (UI-002).
    /// Coordinates Pause panel, Settings handoff, SkipGuidedPrompts toggle, and Quit Confirmation.
    /// </summary>
    public class PauseMenuPresenter
    {
        private readonly IPauseMenuView _view;
        private readonly Action _onResumeRequested;
        private readonly Action _onOpenSettingsRequested;
        private readonly Action _onQuitConfirmed;
        private readonly Func<bool> _getSkipGuidedPrompts;
        private readonly Action<bool> _setSkipGuidedPrompts;

        public bool IsVisible { get; private set; }
        public bool IsQuitConfirmationVisible { get; private set; }
        public bool IsSettingsOpen { get; private set; }
        public PauseMenuViewModel CurrentViewModel { get; private set; }

        public PauseMenuPresenter(
            IPauseMenuView view,
            Action onResumeRequested,
            Action onQuitConfirmed,
            Action onOpenSettingsRequested = null,
            Func<bool> getSkipGuidedPrompts = null,
            Action<bool> setSkipGuidedPrompts = null)
        {
            _view = view ?? throw new ArgumentNullException(nameof(view));
            _onResumeRequested = onResumeRequested;
            _onQuitConfirmed = onQuitConfirmed;
            _onOpenSettingsRequested = onOpenSettingsRequested;
            _getSkipGuidedPrompts = getSkipGuidedPrompts;
            _setSkipGuidedPrompts = setSkipGuidedPrompts;

            PushViewModel();
        }

        public void SetVisible(bool visible)
        {
            IsVisible = visible;
            IsQuitConfirmationVisible = false;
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
            IsSettingsOpen = false;
            _onResumeRequested?.Invoke();
        }

        public void RequestOpenSettings()
        {
            if (!IsVisible || _onOpenSettingsRequested == null)
                return;

            IsQuitConfirmationVisible = false;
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

        public void SetSkipGuidedPrompts(bool skip)
        {
            _setSkipGuidedPrompts?.Invoke(skip);
            PushViewModel();
        }

        public void ShowQuitConfirmation()
        {
            if (!IsVisible || IsSettingsOpen)
                return;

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
            CurrentViewModel = new PauseMenuViewModel
            {
                IsOverlayVisible = IsVisible && !IsSettingsOpen,
                IsMainPanelVisible = IsVisible && !IsSettingsOpen && !IsQuitConfirmationVisible,
                IsQuitConfirmationVisible = IsVisible && !IsSettingsOpen && IsQuitConfirmationVisible,
                IsSettingsOpen = IsSettingsOpen,
                SkipGuidedPrompts = _getSkipGuidedPrompts != null && _getSkipGuidedPrompts(),
                IsSettingsButtonEnabled = _onOpenSettingsRequested != null
            };

            _view.Render(CurrentViewModel);
        }
    }
}