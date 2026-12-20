using System;
using OpticalShop.Adapters.Composition;
using OpticalShop.Application.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace OpticalShop.Adapters.UI
{
    /// <summary>
    /// Dedicated Unity UI Toolkit adapter for /PauseMenuUIDocument (Sort Order = 100 in Inspector),
    /// extracted from FpsHudViewAdapter so Pause natively renders above all station UIs (Sort Order = 20)
    /// without mutating UIDocument.sortingOrder at runtime (UI-002).
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class PauseMenuViewAdapter : MonoBehaviour, IPauseMenuView
    {
        [Header("Input & Sub-Panels")]
        [SerializeField] private CInputHandler _inputHandler;
        [SerializeField] private SettingsViewAdapter _settingsView;

        private UIDocument _uiDocument;
        private PauseMenuPresenter _presenter;
        private UiFocusService _activeFocusService;
        private UiFocusService _fallbackFocusService;
        private bool _isUiWired;

        // Declarative UXML references
        private VisualElement _pauseOverlay;
        private VisualElement _pausePanel;
        private VisualElement _quitConfirmPanel;
        private Label _lblPauseTitle;
        private Button _btnPauseResume;
        private Button _btnPauseSettings;
        private Toggle _toggleSkipGuidedPrompts;
        private Button _btnPauseQuit;
        private Label _lblQuitConfirmTitle;
        private Label _lblQuitConfirmMessage;
        private Button _btnQuitConfirmAccept;
        private Button _btnQuitConfirmCancel;

        public PauseMenuPresenter Presenter => _presenter;
        public PauseMenuViewModel CurrentViewModel { get; private set; }
        public bool IsPauseMenuVisible => _presenter != null && _presenter.IsVisible;
        public bool IsQuitConfirmationVisible => _presenter != null && _presenter.IsQuitConfirmationVisible;
        public bool IsSettingsOpen => _presenter != null && _presenter.IsSettingsOpen;
        public int QuitConfirmedCount { get; private set; }
        public Action QuitActionOverride { get; set; }

        private void Awake()
        {
            _uiDocument = GetComponent<UIDocument>();
        }

        private void OnDisable()
        {
            UnbindControls();
            _isUiWired = false;

            if (IsPauseMenuVisible)
            {
                if (_settingsView != null && _settingsView.IsOpen)
                {
                    _settingsView.Close();
                }

                ReleaseUiFocus();
                _presenter?.SetVisible(false);
            }
        }

        private void Update()
        {
            if (!_isUiWired && _uiDocument != null && _uiDocument.rootVisualElement != null)
            {
                BindVisualTree(_uiDocument.rootVisualElement);
                if (CurrentViewModel != null)
                {
                    Render(CurrentViewModel);
                }
            }
        }

        public void SetSettingsView(SettingsViewAdapter settingsView)
        {
            _settingsView = settingsView;
            RebuildPresenter();
            EnsureUiBound();
        }

        public void EnsureInitialized()
        {
            if (_uiDocument == null)
            {
                _uiDocument = GetComponent<UIDocument>();
            }

            if (_settingsView == null)
            {
                _settingsView = GameCompositionRoot.Instance?.SettingsView
                    ?? FindAnyObjectByType<SettingsViewAdapter>(FindObjectsInactive.Include);
            }

            if (_presenter == null)
            {
                RebuildPresenter();
            }

            EnsureUiBound();
        }

        public void BindVisualTree(VisualElement root)
        {
            UnbindControls();

            if (root == null)
            {
                ClearElementReferences();
                _isUiWired = false;
                return;
            }

            _pauseOverlay = root.Q<VisualElement>("pause-menu-overlay");
            _pausePanel = root.Q<VisualElement>("pause-panel");
            _quitConfirmPanel = root.Q<VisualElement>("pause-quit-confirm-panel");
            _lblPauseTitle = root.Q<Label>("lbl-pause-title");
            _btnPauseResume = root.Q<Button>("btn-pause-resume");
            _btnPauseSettings = root.Q<Button>("btn-pause-settings");
            _toggleSkipGuidedPrompts = root.Q<Toggle>("toggle-pause-skip-guided-prompts");
            _btnPauseQuit = root.Q<Button>("btn-pause-quit");
            _lblQuitConfirmTitle = root.Q<Label>("lbl-pause-quit-title");
            _lblQuitConfirmMessage = root.Q<Label>("lbl-pause-quit-message");
            _btnQuitConfirmAccept = root.Q<Button>("btn-pause-quit-confirm");
            _btnQuitConfirmCancel = root.Q<Button>("btn-pause-quit-cancel");

            ApplyStaticStringKeys();
            BindControls();
            _isUiWired = true;
        }

        public void Render(PauseMenuViewModel vm)
        {
            CurrentViewModel = vm;
            if (vm == null)
                return;

            EnsureUiBound();

            SetElementVisible(_pauseOverlay, vm.IsOverlayVisible);
            SetElementVisible(_pausePanel, vm.IsMainPanelVisible);
            SetElementVisible(_quitConfirmPanel, vm.IsQuitConfirmationVisible);

            _btnPauseSettings?.SetEnabled(vm.IsSettingsButtonEnabled);
            _toggleSkipGuidedPrompts?.SetValueWithoutNotify(vm.SkipGuidedPrompts);
        }

        public void SetPauseMenuVisible(bool visible)
        {
            EnsureInitialized();

            bool wasVisible = IsPauseMenuVisible;

            if (!visible && _settingsView != null && _settingsView.IsOpen)
            {
                _settingsView.Close();
            }

            _presenter.SetVisible(visible);

            if (visible && !wasVisible)
            {
                AcquireUiFocus();
            }
            else if (!visible && wasVisible)
            {
                ReleaseUiFocus();
            }
        }

        public void ResumeFromPause()
        {
            EnsureInitialized();
            _presenter.RequestResume();
        }

        public void OpenSettings()
        {
            EnsureInitialized();
            _presenter.RequestOpenSettings();
        }

        public void ShowQuitConfirmation()
        {
            EnsureInitialized();
            _presenter.ShowQuitConfirmation();
        }

        public void CancelQuitConfirmation()
        {
            EnsureInitialized();
            _presenter.CancelQuitConfirmation();
        }

        public void ConfirmQuitWithoutSaving()
        {
            EnsureInitialized();
            _presenter.ConfirmQuitWithoutSaving();
        }

        private void RebuildPresenter()
        {
            bool wasVisible = _presenter != null && _presenter.IsVisible;

            _presenter = new PauseMenuPresenter(
                this,
                onResumeRequested: HandleResumeRequested,
                onQuitConfirmed: HandleQuitConfirmed,
                onOpenSettingsRequested: _settingsView != null ? (Action)HandleOpenSettingsRequested : null,
                getSkipGuidedPrompts: () => GameCompositionRoot.Instance?.ShopProgressionRepository?.GetProgression()?.SkipGuidedPrompts ?? false,
                setSkipGuidedPrompts: value => GameCompositionRoot.Instance?.ShopProgressionRepository?.GetProgression()?.SetSkipGuidedPrompts(value));

            if (wasVisible)
            {
                _presenter.SetVisible(true);
            }
        }

        private void HandleResumeRequested()
        {
            if (GameCompositionRoot.Instance != null)
            {
                GameCompositionRoot.Instance.SetPaused(false);
            }
            else
            {
                SetPauseMenuVisible(false);
            }
        }

        private void HandleOpenSettingsRequested()
        {
            if (_settingsView == null)
                return;

            _settingsView.Open(onClosed: () => _presenter?.NotifySettingsClosed());
        }

        private void HandleQuitConfirmed()
        {
            QuitConfirmedCount++;

            if (GameCompositionRoot.Instance != null)
            {
                GameCompositionRoot.Instance.SetPaused(false);
                GameCompositionRoot.Instance.UiFocusService?.Clear();
            }
            else
            {
                ReleaseUiFocus();
            }

            Time.timeScale = 1f;
            SessionLaunchContext.Reset();

            if (QuitActionOverride != null)
            {
                QuitActionOverride.Invoke();
                return;
            }

            UnityEngine.Cursor.lockState = CursorLockMode.None;
            UnityEngine.Cursor.visible = true;

            if (UnityEngine.Application.CanStreamedLevelBeLoaded(SessionLaunchContext.TitleScreenSceneName))
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene(SessionLaunchContext.TitleScreenSceneName);
                return;
            }

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            UnityEngine.Application.Quit();
#endif
        }

        private void HandlePauseEscape()
        {
            _presenter?.HandleEscape();
        }

        private void EnsureUiBound()
        {
            if (!_isUiWired && _uiDocument != null && _uiDocument.rootVisualElement != null)
            {
                BindVisualTree(_uiDocument.rootVisualElement);
            }
        }

        private void ApplyStaticStringKeys()
        {
            if (_lblPauseTitle != null) _lblPauseTitle.text = UiStringKeys.PauseTitle;
            if (_btnPauseResume != null) _btnPauseResume.text = UiStringKeys.PauseResume;
            if (_btnPauseSettings != null) _btnPauseSettings.text = UiStringKeys.PauseSettings;
            if (_toggleSkipGuidedPrompts != null) _toggleSkipGuidedPrompts.label = UiStringKeys.PauseSkipGuidedPrompts;
            if (_btnPauseQuit != null) _btnPauseQuit.text = UiStringKeys.PauseQuitToMenu;
            if (_lblQuitConfirmTitle != null) _lblQuitConfirmTitle.text = UiStringKeys.PauseQuitConfirmTitle;
            if (_lblQuitConfirmMessage != null) _lblQuitConfirmMessage.text = UiStringKeys.PauseQuitConfirmMessage;
            if (_btnQuitConfirmAccept != null) _btnQuitConfirmAccept.text = UiStringKeys.PauseQuitConfirmAccept;
            if (_btnQuitConfirmCancel != null) _btnQuitConfirmCancel.text = UiStringKeys.PauseQuitConfirmCancel;
        }

        private void BindControls()
        {
            if (_btnPauseResume != null) _btnPauseResume.clicked += ResumeFromPause;
            if (_btnPauseSettings != null) _btnPauseSettings.clicked += OpenSettings;
            if (_btnPauseQuit != null) _btnPauseQuit.clicked += ShowQuitConfirmation;
            if (_btnQuitConfirmAccept != null) _btnQuitConfirmAccept.clicked += ConfirmQuitWithoutSaving;
            if (_btnQuitConfirmCancel != null) _btnQuitConfirmCancel.clicked += CancelQuitConfirmation;
            _toggleSkipGuidedPrompts?.RegisterValueChangedCallback(OnSkipGuidedPromptsChanged);
        }

        private void UnbindControls()
        {
            if (_btnPauseResume != null) _btnPauseResume.clicked -= ResumeFromPause;
            if (_btnPauseSettings != null) _btnPauseSettings.clicked -= OpenSettings;
            if (_btnPauseQuit != null) _btnPauseQuit.clicked -= ShowQuitConfirmation;
            if (_btnQuitConfirmAccept != null) _btnQuitConfirmAccept.clicked -= ConfirmQuitWithoutSaving;
            if (_btnQuitConfirmCancel != null) _btnQuitConfirmCancel.clicked -= CancelQuitConfirmation;
            _toggleSkipGuidedPrompts?.UnregisterValueChangedCallback(OnSkipGuidedPromptsChanged);
        }

        private void OnSkipGuidedPromptsChanged(ChangeEvent<bool> evt)
        {
            _presenter?.SetSkipGuidedPrompts(evt.newValue);
        }

        private void ClearElementReferences()
        {
            _pauseOverlay = null;
            _pausePanel = null;
            _quitConfirmPanel = null;
            _lblPauseTitle = null;
            _btnPauseResume = null;
            _btnPauseSettings = null;
            _toggleSkipGuidedPrompts = null;
            _btnPauseQuit = null;
            _lblQuitConfirmTitle = null;
            _lblQuitConfirmMessage = null;
            _btnQuitConfirmAccept = null;
            _btnQuitConfirmCancel = null;
        }

        private static void SetElementVisible(VisualElement element, bool visible)
        {
            element?.EnableInClassList(UIConstants.HiddenClass, !visible);
        }

        private UiFocusService ResolveFocusService()
        {
            var service = GameCompositionRoot.Instance?.UiFocusService;
            if (service != null)
                return service;

            if (_fallbackFocusService == null)
            {
                _fallbackFocusService = new UiFocusService(
                    _inputHandler,
                    () => _inputHandler != null ? _inputHandler : (_inputHandler = FindAnyObjectByType<CInputHandler>()));
            }

            return _fallbackFocusService;
        }

        private void AcquireUiFocus()
        {
            _activeFocusService = ResolveFocusService();
            _activeFocusService.PushFocus(this, CInputHandler.InputState.UI, HandlePauseEscape);
        }

        private void ReleaseUiFocus()
        {
            var service = _activeFocusService ?? GameCompositionRoot.Instance?.UiFocusService ?? _fallbackFocusService;
            service?.PopFocus(this);
            _activeFocusService = null;
        }
    }
}