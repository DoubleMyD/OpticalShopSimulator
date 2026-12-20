using System;
using System.Collections.Generic;
using System.Globalization;
using OpticalShop.Application.Ports;

namespace OpticalShop.Application.UI
{
    /// <summary>
    /// Pure C# MVP presenter driving the shared Settings Panel across TitleScreen and Pause Menu (UI-002).
    /// </summary>
    public class SettingsPresenter
    {
        private readonly ISettingsView _view;
        private readonly IGameSettingsStoragePort _storagePort;
        private readonly IGameSettingsApplier _applier;
        private readonly Action _onClosed;

        private readonly List<ResolutionOption> _resolutions = new List<ResolutionOption>();
        private GameSettingsData _current = GameSettingsData.CreateDefault();
        private bool _isDirty;

        public bool IsOpen { get; private set; }
        public GameSettingsData CurrentSettings => _current.Clone();
        public SettingsViewModel CurrentViewModel { get; private set; }

        public SettingsPresenter(
            ISettingsView view,
            IGameSettingsStoragePort storagePort,
            IGameSettingsApplier applier,
            Action onClosed = null)
        {
            _view = view ?? throw new ArgumentNullException(nameof(view));
            _storagePort = storagePort;
            _applier = applier;
            _onClosed = onClosed;

            ReloadFromStorage(applyImmediately: false);
        }

        public void ReloadFromStorage(bool applyImmediately = true)
        {
            var loaded = _storagePort?.Load();
            _current = loaded != null ? loaded.Clone() : GameSettingsData.CreateDefault();
            _current.ClampAndSanitize();
            _isDirty = false;

            RefreshSupportedResolutions();

            if (applyImmediately)
            {
                _applier?.Apply(_current.Clone());
            }

            PushViewModel();
        }

        public void Open()
        {
            RefreshSupportedResolutions();
            IsOpen = true;
            PushViewModel();
        }

        public void Close()
        {
            if (!IsOpen)
                return;

            SaveIfDirty();
            IsOpen = false;
            PushViewModel();
            _onClosed?.Invoke();
        }

        public bool HandleEscape()
        {
            if (!IsOpen)
                return false;

            Close();
            return true;
        }

        public void CommitChanges()
        {
            SaveIfDirty();
        }

        public void SetMasterVolume(float value)
        {
            _current.MasterVolume = value;
            ApplyLiveAndMarkDirty();
        }

        public void SetMusicVolume(float value)
        {
            _current.MusicVolume = value;
            ApplyLiveAndMarkDirty();
        }

        public void SetSfxVolume(float value)
        {
            _current.SfxVolume = value;
            ApplyLiveAndMarkDirty();
        }

        public void SetUiVolume(float value)
        {
            _current.UiVolume = value;
            ApplyLiveAndMarkDirty();
        }

        public void SetMouseSensitivity(float value)
        {
            _current.MouseSensitivity = value;
            ApplyLiveAndMarkDirty();
        }

        public void SetInvertYAxis(bool value)
        {
            _current.InvertYAxis = value;
            ApplyLiveAndSave();
        }

        public void SetFieldOfView(float value)
        {
            _current.FieldOfView = value;
            ApplyLiveAndMarkDirty();
        }

        public void SetResolutionIndex(int index)
        {
            if (index < 0 || index >= _resolutions.Count)
                return;

            var selected = _resolutions[index];
            _current.ResolutionWidth = selected.Width;
            _current.ResolutionHeight = selected.Height;
            ApplyLiveAndSave();
        }

        public void SetWindowModeIndex(int index)
        {
            if (!Enum.IsDefined(typeof(GameWindowMode), index))
                return;

            _current.WindowMode = (GameWindowMode)index;
            ApplyLiveAndSave();
        }

        public void SetVSyncEnabled(bool enabled)
        {
            _current.VSyncEnabled = enabled;
            ApplyLiveAndSave();
        }

        public void SetQualityPresetIndex(int index)
        {
            if (!Enum.IsDefined(typeof(GraphicsQualityPreset), index))
                return;

            _current.QualityPreset = (GraphicsQualityPreset)index;
            ApplyLiveAndSave();
        }

        public void ResetToDefaults()
        {
            _current = GameSettingsData.CreateDefault();
            RefreshSupportedResolutions();

            if (_resolutions.Count > 0)
            {
                var fallback = _applier != null ? _applier.GetCurrentResolution() : _resolutions[_resolutions.Count - 1];
                if (fallback.Width > 0 && fallback.Height > 0)
                {
                    _current.ResolutionWidth = fallback.Width;
                    _current.ResolutionHeight = fallback.Height;
                }
            }

            ApplyLiveAndSave();
        }

        private void ApplyLiveAndMarkDirty()
        {
            _current.ClampAndSanitize();
            _isDirty = true;
            _applier?.Apply(_current.Clone());
            PushViewModel();
        }

        private void ApplyLiveAndSave()
        {
            _current.ClampAndSanitize();
            _isDirty = true;
            _applier?.Apply(_current.Clone());
            SaveIfDirty();
            PushViewModel();
        }

        private void SaveIfDirty()
        {
            if (!_isDirty)
                return;

            _storagePort?.Save(_current.Clone());
            _isDirty = false;
        }

        private void RefreshSupportedResolutions()
        {
            _resolutions.Clear();
            var supported = _applier?.GetSupportedResolutions();
            if (supported != null)
            {
                for (int i = 0; i < supported.Count; i++)
                {
                    var opt = supported[i];
                    if (opt.Width > 0 && opt.Height > 0 && !_resolutions.Contains(opt))
                    {
                        _resolutions.Add(opt);
                    }
                }
            }

            if (_applier != null)
            {
                var currentRes = _applier.GetCurrentResolution();
                if (currentRes.Width > 0 && currentRes.Height > 0 && !_resolutions.Contains(currentRes))
                {
                    _resolutions.Add(currentRes);
                }
            }

            if (_resolutions.Count == 0)
            {
                _resolutions.Add(new ResolutionOption(1920, 1080));
            }

            if (_current.ResolutionWidth > 0 && _current.ResolutionHeight > 0)
            {
                var configured = new ResolutionOption(_current.ResolutionWidth, _current.ResolutionHeight);
                if (!_resolutions.Contains(configured))
                {
                    _resolutions.Add(configured);
                }
            }
        }

        private int ResolveSelectedResolutionIndex()
        {
            if (_resolutions.Count == 0)
                return 0;

            if (_current.ResolutionWidth > 0 && _current.ResolutionHeight > 0)
            {
                for (int i = 0; i < _resolutions.Count; i++)
                {
                    if (_resolutions[i].Width == _current.ResolutionWidth &&
                        _resolutions[i].Height == _current.ResolutionHeight)
                    {
                        return i;
                    }
                }
            }

            if (_applier != null)
            {
                var currentRes = _applier.GetCurrentResolution();
                for (int i = 0; i < _resolutions.Count; i++)
                {
                    if (_resolutions[i].Equals(currentRes))
                        return i;
                }
            }

            return _resolutions.Count - 1;
        }

        private void PushViewModel()
        {
            var resLabels = new List<string>(_resolutions.Count);
            for (int i = 0; i < _resolutions.Count; i++)
            {
                resLabels.Add(_resolutions[i].Label);
            }

            CurrentViewModel = new SettingsViewModel
            {
                IsVisible = IsOpen,
                MasterVolume = _current.MasterVolume,
                MasterVolumeText = FormatPercent(_current.MasterVolume),
                MusicVolume = _current.MusicVolume,
                MusicVolumeText = FormatPercent(_current.MusicVolume),
                SfxVolume = _current.SfxVolume,
                SfxVolumeText = FormatPercent(_current.SfxVolume),
                UiVolume = _current.UiVolume,
                UiVolumeText = FormatPercent(_current.UiVolume),

                MouseSensitivity = _current.MouseSensitivity,
                MouseSensitivityText = string.Format(CultureInfo.InvariantCulture, UiStringKeys.SettingsSensitivityFormat, _current.MouseSensitivity),
                InvertYAxis = _current.InvertYAxis,
                FieldOfView = _current.FieldOfView,
                FieldOfViewText = string.Format(CultureInfo.InvariantCulture, UiStringKeys.SettingsFovFormat, (int)Math.Round(_current.FieldOfView)),

                ResolutionLabels = resLabels,
                SelectedResolutionIndex = ResolveSelectedResolutionIndex(),
                WindowModeLabels = new List<string>
                {
                    UiStringKeys.SettingsWindowModeFullscreen,
                    UiStringKeys.SettingsWindowModeBorderless,
                    UiStringKeys.SettingsWindowModeWindowed
                },
                SelectedWindowModeIndex = (int)_current.WindowMode,
                VSyncEnabled = _current.VSyncEnabled,
                QualityPresetLabels = new List<string>
                {
                    UiStringKeys.SettingsQualityLow,
                    UiStringKeys.SettingsQualityMedium,
                    UiStringKeys.SettingsQualityHigh
                },
                SelectedQualityPresetIndex = (int)_current.QualityPreset
            };

            _view.Render(CurrentViewModel);
        }

        private static string FormatPercent(float normalized)
        {
            int pct = (int)Math.Round(normalized * 100f);
            return string.Format(CultureInfo.InvariantCulture, UiStringKeys.SettingsPercentFormat, pct);
        }
    }
}