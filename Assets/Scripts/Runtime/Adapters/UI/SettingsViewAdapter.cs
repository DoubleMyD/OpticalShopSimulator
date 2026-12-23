using System;
using System.Collections.Generic;
using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.Persistence;
using OpticalShop.Adapters.Settings;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UI;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UIElements;

namespace OpticalShop.Adapters.UI
{
    /// <summary>
    /// Shared Unity UI Toolkit adapter for SettingsPanel.uxml used in both TitleScreen.unity
    /// and OpticalShop.unity (UI-002, Master GDD §20.10).
    /// Strictly declarative UXML/USS binding — zero procedural VisualElement layout.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class SettingsViewAdapter : MonoBehaviour, ISettingsView
    {
        [Header("Audio")]
        [SerializeField] private AudioMixer _audioMixer;

        [Header("Startup")]
        [SerializeField] private bool _applySavedSettingsOnStart = true;

        private UIDocument _uiDocument;
        private SettingsPresenter _presenter;
        private IGameSettingsStoragePort _storagePort;
        private IGameSettingsApplier _applier;
        private Action _onClosedCallback;
        private UiFocusService _activeFocusService;
        private bool _isUiWired;
        private bool _isUpdatingControls;

        // Declarative UXML references
        private VisualElement _overlay;
        private Label _lblTitle;
        private Label _lblSectionAudio;
        private Label _lblSectionControls;
        private Label _lblSectionVideo;

        private Label _lblMaster;
        private Slider _sliderMaster;
        private Label _lblMasterVal;

        private Label _lblMusic;
        private Slider _sliderMusic;
        private Label _lblMusicVal;

        private Label _lblSfx;
        private Slider _sliderSfx;
        private Label _lblSfxVal;

        private Label _lblUi;
        private Slider _sliderUi;
        private Label _lblUiVal;

        private Label _lblSensitivity;
        private Slider _sliderSensitivity;
        private Label _lblSensitivityVal;

        private Label _lblInvertY;
        private Toggle _toggleInvertY;

        private Label _lblFov;
        private Slider _sliderFov;
        private Label _lblFovVal;

        private Label _lblResolution;
        private DropdownField _dropdownResolution;

        private Label _lblWindowMode;
        private DropdownField _dropdownWindowMode;

        private Label _lblVSync;
        private Toggle _toggleVSync;

        private Label _lblQuality;
        private DropdownField _dropdownQuality;

        private Label _lblSectionUpcoming;
        private Label _lblLanguage;
        private Label _lblLanguageDesc;
        private Label _lblLanguageBadge;
        private Label _lblAccessibility;
        private Label _lblAccessibilityDesc;
        private Label _lblAccessibilityBadge;
        private Label _lblKeybindings;
        private Label _lblKeybindingsDesc;
        private Label _lblKeybindingsBadge;

        private Button _btnReset;
        private Button _btnClose;

        public SettingsPresenter Presenter => _presenter;
        public SettingsViewModel CurrentViewModel { get; private set; }
        public bool IsOpen => _presenter != null && _presenter.IsOpen;
        public AudioMixer AudioMixer => _audioMixer;

        private void Awake()
        {
            _uiDocument = GetComponent<UIDocument>();
        }

        private void Start()
        {
            EnsureInitialized();
            if (_applySavedSettingsOnStart)
            {
                _presenter?.ReloadFromStorage(applyImmediately: true);
            }
        }

        private void OnDisable()
        {
            UnbindControls();
            _isUiWired = false;
            _presenter?.CommitChanges();
            ReleaseFocusIfAcquired();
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

        /// <summary>
        /// Allows tests or scene bootstrappers to inject isolated storage/applier/audio mixer cleanly.
        /// </summary>
        public void ConfigureDependencies(
            IGameSettingsStoragePort storagePort = null,
            IGameSettingsApplier applier = null,
            AudioMixer audioMixer = null,
            bool applyImmediately = false)
        {
            if (audioMixer != null)
            {
                _audioMixer = audioMixer;
            }

            _storagePort = storagePort ?? _storagePort ?? new LocalLowGameSettingsStorageAdapter();
            _applier = applier ?? new UnityGameSettingsApplier(_audioMixer);

            RebuildPresenter();
            EnsureUiBound();
            _presenter.ReloadFromStorage(applyImmediately);
        }

        public void EnsureInitialized()
        {
            if (_uiDocument == null)
            {
                _uiDocument = GetComponent<UIDocument>();
            }

            if (_storagePort == null)
            {
                _storagePort = new LocalLowGameSettingsStorageAdapter();
            }

            if (_applier == null)
            {
                _applier = new UnityGameSettingsApplier(_audioMixer);
            }

            if (_presenter == null)
            {
                RebuildPresenter();
            }

            EnsureUiBound();
        }

        public void Open(Action onClosed = null)
        {
            EnsureInitialized();
            _onClosedCallback = onClosed;

            var focusService = GameCompositionRoot.Instance?.UiFocusService;
            if (focusService != null)
            {
                _activeFocusService = focusService;
                _activeFocusService.PushFocus(this, CInputHandler.InputState.UI, HandleFocusEscape);
            }

            _presenter.Open();
        }

        public void Close()
        {
            _presenter?.Close();
        }

        public bool HandleEscape()
        {
            return _presenter != null && _presenter.HandleEscape();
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

            _overlay = root.Q<VisualElement>("settings-overlay");
            _lblTitle = root.Q<Label>("lbl-settings-title");
            _lblSectionAudio = root.Q<Label>("lbl-settings-section-audio");
            _lblSectionControls = root.Q<Label>("lbl-settings-section-controls");
            _lblSectionVideo = root.Q<Label>("lbl-settings-section-video");

            _lblMaster = root.Q<Label>("lbl-settings-master");
            _sliderMaster = root.Q<Slider>("slider-settings-master");
            _lblMasterVal = root.Q<Label>("lbl-settings-master-val");

            _lblMusic = root.Q<Label>("lbl-settings-music");
            _sliderMusic = root.Q<Slider>("slider-settings-music");
            _lblMusicVal = root.Q<Label>("lbl-settings-music-val");

            _lblSfx = root.Q<Label>("lbl-settings-sfx");
            _sliderSfx = root.Q<Slider>("slider-settings-sfx");
            _lblSfxVal = root.Q<Label>("lbl-settings-sfx-val");

            _lblUi = root.Q<Label>("lbl-settings-ui");
            _sliderUi = root.Q<Slider>("slider-settings-ui");
            _lblUiVal = root.Q<Label>("lbl-settings-ui-val");

            _lblSensitivity = root.Q<Label>("lbl-settings-sensitivity");
            _sliderSensitivity = root.Q<Slider>("slider-settings-sensitivity");
            _lblSensitivityVal = root.Q<Label>("lbl-settings-sensitivity-val");

            _lblInvertY = root.Q<Label>("lbl-settings-invert-y");
            _toggleInvertY = root.Q<Toggle>("toggle-settings-invert-y");

            _lblFov = root.Q<Label>("lbl-settings-fov");
            _sliderFov = root.Q<Slider>("slider-settings-fov");
            _lblFovVal = root.Q<Label>("lbl-settings-fov-val");

            _lblResolution = root.Q<Label>("lbl-settings-resolution");
            _dropdownResolution = root.Q<DropdownField>("dropdown-settings-resolution");

            _lblWindowMode = root.Q<Label>("lbl-settings-window-mode");
            _dropdownWindowMode = root.Q<DropdownField>("dropdown-settings-window-mode");

            _lblVSync = root.Q<Label>("lbl-settings-vsync");
            _toggleVSync = root.Q<Toggle>("toggle-settings-vsync");

            _lblQuality = root.Q<Label>("lbl-settings-quality");
            _dropdownQuality = root.Q<DropdownField>("dropdown-settings-quality");

            _lblSectionUpcoming = root.Q<Label>("lbl-settings-section-upcoming");
            _lblLanguage = root.Q<Label>("lbl-settings-language");
            _lblLanguageDesc = root.Q<Label>("lbl-settings-language-desc");
            _lblLanguageBadge = root.Q<Label>("lbl-settings-language-badge");
            _lblAccessibility = root.Q<Label>("lbl-settings-accessibility");
            _lblAccessibilityDesc = root.Q<Label>("lbl-settings-accessibility-desc");
            _lblAccessibilityBadge = root.Q<Label>("lbl-settings-accessibility-badge");
            _lblKeybindings = root.Q<Label>("lbl-settings-keybindings");
            _lblKeybindingsDesc = root.Q<Label>("lbl-settings-keybindings-desc");
            _lblKeybindingsBadge = root.Q<Label>("lbl-settings-keybindings-badge");

            _btnReset = root.Q<Button>("btn-settings-reset");
            _btnClose = root.Q<Button>("btn-settings-close");

            ApplyStaticStringKeys();
            BindControls();
            _isUiWired = true;
        }

        public void Render(SettingsViewModel vm)
        {
            CurrentViewModel = vm;
            if (vm == null)
                return;

            EnsureUiBound();

            _overlay?.EnableInClassList(UIConstants.HiddenClass, !vm.IsVisible);

            _isUpdatingControls = true;
            try
            {
                _sliderMaster?.SetValueWithoutNotify(vm.MasterVolume);
                if (_lblMasterVal != null) _lblMasterVal.text = vm.MasterVolumeText;

                _sliderMusic?.SetValueWithoutNotify(vm.MusicVolume);
                if (_lblMusicVal != null) _lblMusicVal.text = vm.MusicVolumeText;

                _sliderSfx?.SetValueWithoutNotify(vm.SfxVolume);
                if (_lblSfxVal != null) _lblSfxVal.text = vm.SfxVolumeText;

                _sliderUi?.SetValueWithoutNotify(vm.UiVolume);
                if (_lblUiVal != null) _lblUiVal.text = vm.UiVolumeText;

                _sliderSensitivity?.SetValueWithoutNotify(vm.MouseSensitivity);
                if (_lblSensitivityVal != null) _lblSensitivityVal.text = vm.MouseSensitivityText;

                _toggleInvertY?.SetValueWithoutNotify(vm.InvertYAxis);

                _sliderFov?.SetValueWithoutNotify(vm.FieldOfView);
                if (_lblFovVal != null) _lblFovVal.text = vm.FieldOfViewText;

                SyncDropdown(_dropdownResolution, vm.ResolutionLabels, vm.SelectedResolutionIndex);
                SyncDropdown(_dropdownWindowMode, vm.WindowModeLabels, vm.SelectedWindowModeIndex);
                _toggleVSync?.SetValueWithoutNotify(vm.VSyncEnabled);
                SyncDropdown(_dropdownQuality, vm.QualityPresetLabels, vm.SelectedQualityPresetIndex);
            }
            finally
            {
                _isUpdatingControls = false;
            }
        }

        private void RebuildPresenter()
        {
            _presenter = new SettingsPresenter(
                this,
                _storagePort,
                _applier,
                onClosed: HandlePresenterClosed);
        }

        private void HandleFocusEscape()
        {
            _presenter?.Close();
        }

        private void HandlePresenterClosed()
        {
            ReleaseFocusIfAcquired();

            var callback = _onClosedCallback;
            _onClosedCallback = null;
            callback?.Invoke();
        }

        private void ReleaseFocusIfAcquired()
        {
            if (_activeFocusService != null)
            {
                _activeFocusService.PopFocus(this);
                _activeFocusService = null;
            }
        }

        private void EnsureUiBound()
        {
            if (!_isUiWired && _uiDocument != null && _uiDocument.rootVisualElement != null)
            {
                BindVisualTree(_uiDocument.rootVisualElement);
            }
        }

        private static void SyncDropdown(DropdownField dropdown, List<string> labels, int selectedIndex)
        {
            if (dropdown == null || labels == null || labels.Count == 0)
                return;

            bool needsChoicesUpdate = dropdown.choices == null || dropdown.choices.Count != labels.Count;
            if (!needsChoicesUpdate)
            {
                for (int i = 0; i < labels.Count; i++)
                {
                    if (!string.Equals(dropdown.choices[i], labels[i], StringComparison.Ordinal))
                    {
                        needsChoicesUpdate = true;
                        break;
                    }
                }
            }

            if (needsChoicesUpdate)
            {
                dropdown.choices = new List<string>(labels);
            }

            int safeIndex = Mathf.Clamp(selectedIndex, 0, labels.Count - 1);
            dropdown.SetValueWithoutNotify(labels[safeIndex]);
        }

        private void ApplyStaticStringKeys()
        {
            if (_lblTitle != null) _lblTitle.text = UiStringKeys.SettingsTitle;
            if (_lblSectionAudio != null) _lblSectionAudio.text = UiStringKeys.SettingsSectionAudio;
            if (_lblSectionControls != null) _lblSectionControls.text = UiStringKeys.SettingsSectionControls;
            if (_lblSectionVideo != null) _lblSectionVideo.text = UiStringKeys.SettingsSectionVideo;

            if (_lblMaster != null) _lblMaster.text = UiStringKeys.SettingsMasterVolume;
            if (_lblMusic != null) _lblMusic.text = UiStringKeys.SettingsMusicVolume;
            if (_lblSfx != null) _lblSfx.text = UiStringKeys.SettingsSfxVolume;
            if (_lblUi != null) _lblUi.text = UiStringKeys.SettingsUiVolume;

            if (_lblSensitivity != null) _lblSensitivity.text = UiStringKeys.SettingsMouseSensitivity;
            if (_lblInvertY != null) _lblInvertY.text = UiStringKeys.SettingsInvertY;
            if (_lblFov != null) _lblFov.text = UiStringKeys.SettingsFov;

            if (_lblResolution != null) _lblResolution.text = UiStringKeys.SettingsResolution;
            if (_lblWindowMode != null) _lblWindowMode.text = UiStringKeys.SettingsWindowMode;
            if (_lblVSync != null) _lblVSync.text = UiStringKeys.SettingsVSync;
            if (_lblQuality != null) _lblQuality.text = UiStringKeys.SettingsQualityPreset;

            if (_lblSectionUpcoming != null) _lblSectionUpcoming.text = UiStringKeys.SettingsSectionUpcoming;
            if (_lblLanguage != null) _lblLanguage.text = UiStringKeys.SettingsLanguageLabel;
            if (_lblLanguageDesc != null) _lblLanguageDesc.text = UiStringKeys.SettingsLanguageDesc;
            if (_lblLanguageBadge != null) _lblLanguageBadge.text = UiStringKeys.SettingsUpcomingBadge;
            if (_lblAccessibility != null) _lblAccessibility.text = UiStringKeys.SettingsAccessibilityLabel;
            if (_lblAccessibilityDesc != null) _lblAccessibilityDesc.text = UiStringKeys.SettingsAccessibilityDesc;
            if (_lblAccessibilityBadge != null) _lblAccessibilityBadge.text = UiStringKeys.SettingsUpcomingBadge;
            if (_lblKeybindings != null) _lblKeybindings.text = UiStringKeys.SettingsKeybindingsLabel;
            if (_lblKeybindingsDesc != null) _lblKeybindingsDesc.text = UiStringKeys.SettingsKeybindingsDesc;
            if (_lblKeybindingsBadge != null) _lblKeybindingsBadge.text = UiStringKeys.SettingsUpcomingBadge;

            if (_btnReset != null) _btnReset.text = UiStringKeys.SettingsResetDefaults;
            if (_btnClose != null) _btnClose.text = UiStringKeys.SettingsClose;
        }

        private void BindControls()
        {
            _sliderMaster?.RegisterValueChangedCallback(OnMasterChanged);
            _sliderMusic?.RegisterValueChangedCallback(OnMusicChanged);
            _sliderSfx?.RegisterValueChangedCallback(OnSfxChanged);
            _sliderUi?.RegisterValueChangedCallback(OnUiChanged);
            _sliderSensitivity?.RegisterValueChangedCallback(OnSensitivityChanged);
            _toggleInvertY?.RegisterValueChangedCallback(OnInvertYChanged);
            _sliderFov?.RegisterValueChangedCallback(OnFovChanged);

            _sliderMaster?.RegisterCallback<PointerUpEvent>(OnSliderCommit);
            _sliderMusic?.RegisterCallback<PointerUpEvent>(OnSliderCommit);
            _sliderSfx?.RegisterCallback<PointerUpEvent>(OnSliderCommit);
            _sliderUi?.RegisterCallback<PointerUpEvent>(OnSliderCommit);
            _sliderSensitivity?.RegisterCallback<PointerUpEvent>(OnSliderCommit);
            _sliderFov?.RegisterCallback<PointerUpEvent>(OnSliderCommit);

            _dropdownResolution?.RegisterValueChangedCallback(OnResolutionChanged);
            _dropdownWindowMode?.RegisterValueChangedCallback(OnWindowModeChanged);
            _toggleVSync?.RegisterValueChangedCallback(OnVSyncChanged);
            _dropdownQuality?.RegisterValueChangedCallback(OnQualityChanged);

            if (_btnReset != null) _btnReset.clicked += OnResetClicked;
            if (_btnClose != null) _btnClose.clicked += OnCloseClicked;
        }

        private void UnbindControls()
        {
            _sliderMaster?.UnregisterValueChangedCallback(OnMasterChanged);
            _sliderMusic?.UnregisterValueChangedCallback(OnMusicChanged);
            _sliderSfx?.UnregisterValueChangedCallback(OnSfxChanged);
            _sliderUi?.UnregisterValueChangedCallback(OnUiChanged);
            _sliderSensitivity?.UnregisterValueChangedCallback(OnSensitivityChanged);
            _toggleInvertY?.UnregisterValueChangedCallback(OnInvertYChanged);
            _sliderFov?.UnregisterValueChangedCallback(OnFovChanged);

            _sliderMaster?.UnregisterCallback<PointerUpEvent>(OnSliderCommit);
            _sliderMusic?.UnregisterCallback<PointerUpEvent>(OnSliderCommit);
            _sliderSfx?.UnregisterCallback<PointerUpEvent>(OnSliderCommit);
            _sliderUi?.UnregisterCallback<PointerUpEvent>(OnSliderCommit);
            _sliderSensitivity?.UnregisterCallback<PointerUpEvent>(OnSliderCommit);
            _sliderFov?.UnregisterCallback<PointerUpEvent>(OnSliderCommit);

            _dropdownResolution?.UnregisterValueChangedCallback(OnResolutionChanged);
            _dropdownWindowMode?.UnregisterValueChangedCallback(OnWindowModeChanged);
            _toggleVSync?.UnregisterValueChangedCallback(OnVSyncChanged);
            _dropdownQuality?.UnregisterValueChangedCallback(OnQualityChanged);

            if (_btnReset != null) _btnReset.clicked -= OnResetClicked;
            if (_btnClose != null) _btnClose.clicked -= OnCloseClicked;
        }

        private void ClearElementReferences()
        {
            _overlay = null;
            _lblTitle = null;
            _lblSectionAudio = null;
            _lblSectionControls = null;
            _lblSectionVideo = null;
            _lblMaster = null;
            _sliderMaster = null;
            _lblMasterVal = null;
            _lblMusic = null;
            _sliderMusic = null;
            _lblMusicVal = null;
            _lblSfx = null;
            _sliderSfx = null;
            _lblSfxVal = null;
            _lblUi = null;
            _sliderUi = null;
            _lblUiVal = null;
            _lblSensitivity = null;
            _sliderSensitivity = null;
            _lblSensitivityVal = null;
            _lblInvertY = null;
            _toggleInvertY = null;
            _lblFov = null;
            _sliderFov = null;
            _lblFovVal = null;
            _lblResolution = null;
            _dropdownResolution = null;
            _lblWindowMode = null;
            _dropdownWindowMode = null;
            _lblVSync = null;
            _toggleVSync = null;
            _lblQuality = null;
            _dropdownQuality = null;
            _lblSectionUpcoming = null;
            _lblLanguage = null;
            _lblLanguageDesc = null;
            _lblLanguageBadge = null;
            _lblAccessibility = null;
            _lblAccessibilityDesc = null;
            _lblAccessibilityBadge = null;
            _lblKeybindings = null;
            _lblKeybindingsDesc = null;
            _lblKeybindingsBadge = null;
            _btnReset = null;
            _btnClose = null;
        }

        private void OnMasterChanged(ChangeEvent<float> evt)
        {
            if (!_isUpdatingControls) _presenter?.SetMasterVolume(evt.newValue);
        }

        private void OnMusicChanged(ChangeEvent<float> evt)
        {
            if (!_isUpdatingControls) _presenter?.SetMusicVolume(evt.newValue);
        }

        private void OnSfxChanged(ChangeEvent<float> evt)
        {
            if (!_isUpdatingControls) _presenter?.SetSfxVolume(evt.newValue);
        }

        private void OnUiChanged(ChangeEvent<float> evt)
        {
            if (!_isUpdatingControls) _presenter?.SetUiVolume(evt.newValue);
        }

        private void OnSensitivityChanged(ChangeEvent<float> evt)
        {
            if (!_isUpdatingControls) _presenter?.SetMouseSensitivity(evt.newValue);
        }

        private void OnInvertYChanged(ChangeEvent<bool> evt)
        {
            if (!_isUpdatingControls) _presenter?.SetInvertYAxis(evt.newValue);
        }

        private void OnFovChanged(ChangeEvent<float> evt)
        {
            if (!_isUpdatingControls) _presenter?.SetFieldOfView(evt.newValue);
        }

        private void OnSliderCommit(PointerUpEvent evt)
        {
            _presenter?.CommitChanges();
        }

        private void OnResolutionChanged(ChangeEvent<string> evt)
        {
            if (_isUpdatingControls || _dropdownResolution == null) return;
            _presenter?.SetResolutionIndex(_dropdownResolution.index);
        }

        private void OnWindowModeChanged(ChangeEvent<string> evt)
        {
            if (_isUpdatingControls || _dropdownWindowMode == null) return;
            _presenter?.SetWindowModeIndex(_dropdownWindowMode.index);
        }

        private void OnVSyncChanged(ChangeEvent<bool> evt)
        {
            if (!_isUpdatingControls) _presenter?.SetVSyncEnabled(evt.newValue);
        }

        private void OnQualityChanged(ChangeEvent<string> evt)
        {
            if (_isUpdatingControls || _dropdownQuality == null) return;
            _presenter?.SetQualityPresetIndex(_dropdownQuality.index);
        }

        private void OnResetClicked() => _presenter?.ResetToDefaults();
        private void OnCloseClicked() => _presenter?.Close();
    }
}