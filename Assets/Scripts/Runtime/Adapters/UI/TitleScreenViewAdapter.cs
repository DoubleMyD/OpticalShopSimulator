using System;
using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.Persistence;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace OpticalShop.Adapters.UI
{
    /// <summary>
    /// Unity UI Toolkit adapter binding declarative TitleScreen.uxml elements
    /// to the pure C# TitleScreenPresenter (UI-001).
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class TitleScreenViewAdapter : MonoBehaviour, ITitleScreenView
    {
        [Header("Sub-Panels")]
        [SerializeField] private SettingsViewAdapter _settingsView;

        private UIDocument _uiDocument;
        private TitleScreenPresenter _presenter;
        private ISaveStoragePort _storagePort;
        private IJsonSerializerPort _serializerPort;
        private Action _onStartNewGameOverride;
        private Action _onContinueGameOverride;
        private Action _onQuitGameOverride;
        private Action _onOpenSettingsHook;
        private string _slotKey = SessionLaunchContext.DefaultSaveSlotKey;
        private bool _isUiWired;

        // Declarative UXML references
        private Label _lblGameName;
        private Label _lblSubtitle;
        private Label _lblSaveSummary;
        private Label _lblStatusNotice;
        private Button _btnContinue;
        private Button _btnNewGame;
        private Button _btnSettings;
        private Button _btnQuit;
        private VisualElement _overwriteOverlay;
        private Label _lblOverwriteTitle;
        private Label _lblOverwriteMessage;
        private Button _btnOverwriteConfirm;
        private Button _btnOverwriteCancel;

        public TitleScreenPresenter Presenter => _presenter;
        public TitleScreenViewModel CurrentViewModel { get; private set; }
        public bool IsContinueEnabled => CurrentViewModel != null && CurrentViewModel.IsContinueEnabled;
        public bool IsOverwriteConfirmationVisible => CurrentViewModel != null && CurrentViewModel.IsOverwriteConfirmationVisible;

        private void Awake()
        {
            _uiDocument = GetComponent<UIDocument>();
        }

        private void OnEnable()
        {
            Time.timeScale = 1f;
            UnityEngine.Cursor.lockState = CursorLockMode.None;
            UnityEngine.Cursor.visible = true;

            EnsureInitialized();
            _presenter?.Refresh();
        }

        private void OnDisable()
        {
            UnbindButtonCallbacks();
            _isUiWired = false;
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
                else
                {
                    _presenter?.Refresh();
                }
            }

#if ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                if (_settingsView != null && _settingsView.IsOpen)
                {
                    _settingsView.HandleEscape();
                }
                else
                {
                    _presenter?.HandleEscape();
                }
            }
#endif
        }

        /// <summary>
        /// Allows PlayMode tests or UI-002 Settings integration to inject isolated storage/hooks cleanly.
        /// </summary>
        public void ConfigureDependencies(
            ISaveStoragePort storagePort,
            IJsonSerializerPort serializerPort = null,
            Action onStartNewGame = null,
            Action onContinueGame = null,
            Action onQuitGame = null,
            Action onOpenSettings = null,
            string slotKey = SessionLaunchContext.DefaultSaveSlotKey)
        {
            _storagePort = storagePort;
            _serializerPort = serializerPort ?? new JsonSerializerAdapter();
            _onStartNewGameOverride = onStartNewGame;
            _onContinueGameOverride = onContinueGame;
            _onQuitGameOverride = onQuitGame;
            _onOpenSettingsHook = onOpenSettings;
            _slotKey = string.IsNullOrWhiteSpace(slotKey) ? SessionLaunchContext.DefaultSaveSlotKey : slotKey;

            RebuildPresenter();
            EnsureUiBound();
            _presenter.Refresh();
        }

        public void SetSettingsHandler(Action onOpenSettings)
        {
            _onOpenSettingsHook = onOpenSettings;
            RebuildPresenter();
            EnsureUiBound();
            _presenter.Refresh();
        }

        public void EnsureInitialized()
        {
            if (_uiDocument == null)
            {
                _uiDocument = GetComponent<UIDocument>();
            }

            if (_storagePort == null)
            {
                _storagePort = new LocalLowSaveStorageAdapter();
            }

            if (_serializerPort == null)
            {
                _serializerPort = new JsonSerializerAdapter();
            }

            if (_settingsView == null)
            {
                _settingsView = FindAnyObjectByType<SettingsViewAdapter>(FindObjectsInactive.Include);
            }

            if (_presenter == null)
            {
                RebuildPresenter();
            }

            EnsureUiBound();
        }

        public void BindVisualTree(VisualElement root)
        {
            UnbindButtonCallbacks();

            if (root == null)
            {
                ClearElementReferences();
                _isUiWired = false;
                return;
            }

            _lblGameName = root.Q<Label>("lbl-title-game-name");
            _lblSubtitle = root.Q<Label>("lbl-title-subtitle");
            _lblSaveSummary = root.Q<Label>("lbl-title-save-summary");
            _lblStatusNotice = root.Q<Label>("lbl-title-status-notice");
            _btnContinue = root.Q<Button>("btn-title-continue");
            _btnNewGame = root.Q<Button>("btn-title-new-game");
            _btnSettings = root.Q<Button>("btn-title-settings");
            _btnQuit = root.Q<Button>("btn-title-quit");
            _overwriteOverlay = root.Q<VisualElement>("title-overwrite-overlay");
            _lblOverwriteTitle = root.Q<Label>("lbl-title-overwrite-title");
            _lblOverwriteMessage = root.Q<Label>("lbl-title-overwrite-message");
            _btnOverwriteConfirm = root.Q<Button>("btn-title-overwrite-confirm");
            _btnOverwriteCancel = root.Q<Button>("btn-title-overwrite-cancel");

            ApplyStaticStringKeys();
            BindButtonCallbacks();
            _isUiWired = true;
        }

        public void Render(TitleScreenViewModel viewModel)
        {
            CurrentViewModel = viewModel;
            if (viewModel == null)
                return;

            EnsureUiBound();

            if (_lblGameName != null)
                _lblGameName.text = viewModel.GameTitle;

            if (_lblSubtitle != null)
                _lblSubtitle.text = viewModel.Subtitle;

            if (_lblSaveSummary != null)
            {
                _lblSaveSummary.text = viewModel.SaveSummaryText;
                _lblSaveSummary.EnableInClassList("title-save-summary--empty", !viewModel.HasValidSave);
            }

            if (_lblStatusNotice != null)
            {
                bool hasNotice = !string.IsNullOrEmpty(viewModel.StatusNoticeText);
                _lblStatusNotice.text = viewModel.StatusNoticeText ?? string.Empty;
                _lblStatusNotice.EnableInClassList(UIConstants.HiddenClass, !hasNotice);
            }

            if (_btnContinue != null)
                _btnContinue.SetEnabled(viewModel.IsContinueEnabled);

            if (_btnSettings != null)
            {
                _btnSettings.text = viewModel.SettingsButtonText;
                _btnSettings.SetEnabled(viewModel.IsSettingsEnabled);
            }

            _overwriteOverlay?.EnableInClassList(UIConstants.HiddenClass, !viewModel.IsOverwriteConfirmationVisible);
        }

        private void RebuildPresenter()
        {
            if (_settingsView == null)
            {
                _settingsView = FindAnyObjectByType<SettingsViewAdapter>(FindObjectsInactive.Include);
            }

            Action effectiveSettingsHandler = _onOpenSettingsHook
                ?? (_settingsView != null ? (Action)OpenSettingsPanel : null);

            _presenter = new TitleScreenPresenter(
                this,
                _storagePort,
                _serializerPort,
                onStartNewGame: HandleStartNewGame,
                onContinueGame: HandleContinueGame,
                onQuitGame: HandleQuitGame,
                onOpenSettings: effectiveSettingsHandler,
                slotKey: _slotKey);
        }

        public void OpenSettingsPanel()
        {
            if (_settingsView == null)
            {
                _settingsView = FindAnyObjectByType<SettingsViewAdapter>(FindObjectsInactive.Include);
            }

            _settingsView?.Open();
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
            if (_lblGameName != null) _lblGameName.text = UiStringKeys.TitleGameName;
            if (_lblSubtitle != null) _lblSubtitle.text = UiStringKeys.TitleSubtitle;
            if (_btnContinue != null) _btnContinue.text = UiStringKeys.TitleContinueButton;
            if (_btnNewGame != null) _btnNewGame.text = UiStringKeys.TitleNewGameButton;
            if (_btnSettings != null) _btnSettings.text = UiStringKeys.TitleSettingsComingSoonButton;
            if (_btnQuit != null) _btnQuit.text = UiStringKeys.TitleQuitButton;
            if (_lblOverwriteTitle != null) _lblOverwriteTitle.text = UiStringKeys.TitleOverwriteConfirmTitle;
            if (_lblOverwriteMessage != null) _lblOverwriteMessage.text = UiStringKeys.TitleOverwriteConfirmMessage;
            if (_btnOverwriteConfirm != null) _btnOverwriteConfirm.text = UiStringKeys.TitleOverwriteConfirmAccept;
            if (_btnOverwriteCancel != null) _btnOverwriteCancel.text = UiStringKeys.TitleOverwriteConfirmCancel;
        }

        private void BindButtonCallbacks()
        {
            if (_btnContinue != null) _btnContinue.clicked += HandleContinueClicked;
            if (_btnNewGame != null) _btnNewGame.clicked += HandleNewGameClicked;
            if (_btnSettings != null) _btnSettings.clicked += HandleSettingsClicked;
            if (_btnQuit != null) _btnQuit.clicked += HandleQuitClicked;
            if (_btnOverwriteConfirm != null) _btnOverwriteConfirm.clicked += HandleOverwriteConfirmClicked;
            if (_btnOverwriteCancel != null) _btnOverwriteCancel.clicked += HandleOverwriteCancelClicked;
        }

        private void UnbindButtonCallbacks()
        {
            if (_btnContinue != null) _btnContinue.clicked -= HandleContinueClicked;
            if (_btnNewGame != null) _btnNewGame.clicked -= HandleNewGameClicked;
            if (_btnSettings != null) _btnSettings.clicked -= HandleSettingsClicked;
            if (_btnQuit != null) _btnQuit.clicked -= HandleQuitClicked;
            if (_btnOverwriteConfirm != null) _btnOverwriteConfirm.clicked -= HandleOverwriteConfirmClicked;
            if (_btnOverwriteCancel != null) _btnOverwriteCancel.clicked -= HandleOverwriteCancelClicked;
        }

        private void ClearElementReferences()
        {
            _lblGameName = null;
            _lblSubtitle = null;
            _lblSaveSummary = null;
            _lblStatusNotice = null;
            _btnContinue = null;
            _btnNewGame = null;
            _btnSettings = null;
            _btnQuit = null;
            _overwriteOverlay = null;
            _lblOverwriteTitle = null;
            _lblOverwriteMessage = null;
            _btnOverwriteConfirm = null;
            _btnOverwriteCancel = null;
        }

        private void HandleContinueClicked() => _presenter?.RequestContinue();
        private void HandleNewGameClicked() => _presenter?.RequestNewGame();
        private void HandleSettingsClicked() => _presenter?.RequestSettings();
        private void HandleQuitClicked() => _presenter?.RequestQuit();
        private void HandleOverwriteConfirmClicked() => _presenter?.ConfirmNewGameOverwrite();
        private void HandleOverwriteCancelClicked() => _presenter?.CancelNewGameOverwrite();

        private void HandleStartNewGame()
        {
            if (_onStartNewGameOverride != null)
            {
                _onStartNewGameOverride.Invoke();
                return;
            }

            SessionLaunchContext.RequestNewGame(_slotKey, _storagePort);
            SceneManager.LoadScene(SessionLaunchContext.GameplaySceneName);
        }

        private void HandleContinueGame()
        {
            if (_onContinueGameOverride != null)
            {
                _onContinueGameOverride.Invoke();
                return;
            }

            SessionLaunchContext.RequestContinue(_slotKey, _storagePort);
            SceneManager.LoadScene(SessionLaunchContext.GameplaySceneName);
        }

        private void HandleQuitGame()
        {
            if (_onQuitGameOverride != null)
            {
                _onQuitGameOverride.Invoke();
                return;
            }

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            UnityEngine.Application.Quit();
#endif
        }
    }
}