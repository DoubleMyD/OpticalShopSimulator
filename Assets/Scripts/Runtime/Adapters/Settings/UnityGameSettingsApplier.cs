using System;
using System.Collections.Generic;
using OpticalShop.Application.Ports;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Audio;

namespace OpticalShop.Adapters.Settings
{
    /// <summary>
    /// Applies GameSettingsData live to DefaultMixer.mixer, player camera/controls, and Unity display/quality settings.
    /// </summary>
    public class UnityGameSettingsApplier : IGameSettingsApplier
    {
        public const string MasterVolumeParam = "MasterVolume";
        public const string MusicVolumeParam = "MusicVolume";
        public const string SfxVolumeParam = "SFXVolume";
        public const string UiVolumeParam = "MenuVolume";

        public const float MinDecibels = -80f;
        public const float MaxDecibels = 0f;

        private readonly AudioMixer _audioMixer;
        private readonly Func<CPlayerController> _playerResolver;
        private readonly Action<float> _fovApplierOverride;
        private readonly bool _applyDisplaySettings;

        public UnityGameSettingsApplier(
            AudioMixer audioMixer = null,
            Func<CPlayerController> playerResolver = null,
            Action<float> fovApplierOverride = null,
            bool applyDisplaySettings = true)
        {
            _audioMixer = audioMixer;
            _playerResolver = playerResolver;
            _fovApplierOverride = fovApplierOverride;
            _applyDisplaySettings = applyDisplaySettings;
        }

        public static float LinearToDecibels(float normalizedVolume)
        {
            float clamped = Mathf.Clamp01(normalizedVolume);
            if (clamped <= 0.0001f)
                return MinDecibels;

            return Mathf.Clamp(Mathf.Log10(clamped) * 20f, MinDecibels, MaxDecibels);
        }

        public IReadOnlyList<ResolutionOption> GetSupportedResolutions()
        {
            var result = new List<ResolutionOption>();
            var native = Screen.resolutions;
            if (native != null)
            {
                for (int i = 0; i < native.Length; i++)
                {
                    var opt = new ResolutionOption(native[i].width, native[i].height);
                    if (opt.Width >= 800 && opt.Height >= 600 && !result.Contains(opt))
                    {
                        result.Add(opt);
                    }
                }
            }

            if (result.Count == 0)
            {
                var cur = GetCurrentResolution();
                if (cur.Width > 0 && cur.Height > 0)
                {
                    result.Add(cur);
                }
                else
                {
                    result.Add(new ResolutionOption(1920, 1080));
                }
            }

            return result;
        }

        public ResolutionOption GetCurrentResolution()
        {
            int w = Screen.width > 0 ? Screen.width : Screen.currentResolution.width;
            int h = Screen.height > 0 ? Screen.height : Screen.currentResolution.height;
            if (w <= 0 || h <= 0)
                return new ResolutionOption(1920, 1080);

            return new ResolutionOption(w, h);
        }

        public void Apply(GameSettingsData settings)
        {
            if (settings == null)
                return;

            var sanitized = settings.Clone();
            sanitized.ClampAndSanitize();

            ApplyAudio(sanitized);
            ApplyControlsAndCamera(sanitized);
            ApplyVideoAndQuality(sanitized);
        }

        private void ApplyAudio(GameSettingsData settings)
        {
            if (_audioMixer == null)
                return;

            _audioMixer.SetFloat(MasterVolumeParam, LinearToDecibels(settings.MasterVolume));
            _audioMixer.SetFloat(MusicVolumeParam, LinearToDecibels(settings.MusicVolume));
            _audioMixer.SetFloat(SfxVolumeParam, LinearToDecibels(settings.SfxVolume));
            _audioMixer.SetFloat(UiVolumeParam, LinearToDecibels(settings.UiVolume));
        }

        private void ApplyControlsAndCamera(GameSettingsData settings)
        {
            var player = _playerResolver != null
                ? _playerResolver.Invoke()
                : UnityEngine.Object.FindAnyObjectByType<CPlayerController>(FindObjectsInactive.Include);

            if (player != null)
            {
                player.SetRotationSpeed(settings.MouseSensitivity);
                player.SetInvertYAxis(settings.InvertYAxis);
            }
            else
            {
                var camController = UnityEngine.Object.FindAnyObjectByType<CCameraController>(FindObjectsInactive.Include);
                if (camController != null)
                {
                    camController.SetRotationSpeed(settings.MouseSensitivity);
                    camController.SetInvertYAxis(settings.InvertYAxis);
                }
            }

            ApplyFieldOfView(settings.FieldOfView, player);
        }

        private void ApplyFieldOfView(float fov, CPlayerController player)
        {
            if (_fovApplierOverride != null)
            {
                _fovApplierOverride.Invoke(fov);
                return;
            }

            CinemachineCamera targetCm = FindPlayerFollowCinemachineCamera(player);
            if (targetCm != null)
            {
                var lens = targetCm.Lens;
                lens.FieldOfView = fov;
                targetCm.Lens = lens;
                return;
            }

            if (Camera.main != null)
            {
                Camera.main.fieldOfView = fov;
            }
        }

        private static CinemachineCamera FindPlayerFollowCinemachineCamera(CPlayerController player)
        {
            var cameras = UnityEngine.Object.FindObjectsByType<CinemachineCamera>(FindObjectsInactive.Include);
            if (cameras == null || cameras.Length == 0)
                return null;

            Transform playerCamTarget = player != null && player.CinemachineCameraTarget != null
                ? player.CinemachineCameraTarget.transform
                : null;

            for (int i = 0; i < cameras.Length; i++)
            {
                var cam = cameras[i];
                if (cam == null) continue;

                if (playerCamTarget != null && cam.Follow == playerCamTarget)
                    return cam;

                if (cam.Follow != null && (cam.Follow.CompareTag("CinemachineTarget") || cam.Follow.name == "PlayerCameraRoot"))
                    return cam;
            }

            return null;
        }

        private void ApplyVideoAndQuality(GameSettingsData settings)
        {
            QualitySettings.vSyncCount = settings.VSyncEnabled ? 1 : 0;

            int qualityIndex = MapQualityPresetToUnityLevel(settings.QualityPreset, QualitySettings.names?.Length ?? 0);
            if (qualityIndex >= 0 && QualitySettings.GetQualityLevel() != qualityIndex)
            {
                QualitySettings.SetQualityLevel(qualityIndex, applyExpensiveChanges: true);
            }

            if (!_applyDisplaySettings || !UnityEngine.Application.isPlaying)
                return;

#if !UNITY_EDITOR
            FullScreenMode mode = MapWindowMode(settings.WindowMode);
            if (settings.ResolutionWidth > 0 && settings.ResolutionHeight > 0)
            {
                if (Screen.width != settings.ResolutionWidth ||
                    Screen.height != settings.ResolutionHeight ||
                    Screen.fullScreenMode != mode)
                {
                    Screen.SetResolution(settings.ResolutionWidth, settings.ResolutionHeight, mode);
                }
            }
            else if (Screen.fullScreenMode != mode)
            {
                Screen.fullScreenMode = mode;
            }
#endif
        }

        public static int MapQualityPresetToUnityLevel(GraphicsQualityPreset preset, int qualityLevelCount)
        {
            if (qualityLevelCount <= 0)
                return -1;

            if (qualityLevelCount == 1)
                return 0;

            switch (preset)
            {
                case GraphicsQualityPreset.Low:
                    return 0;
                case GraphicsQualityPreset.Medium:
                    return (qualityLevelCount - 1) / 2;
                case GraphicsQualityPreset.High:
                default:
                    return qualityLevelCount - 1;
            }
        }

        public static FullScreenMode MapWindowMode(GameWindowMode mode)
        {
            switch (mode)
            {
                case GameWindowMode.Fullscreen:
                    return FullScreenMode.ExclusiveFullScreen;
                case GameWindowMode.Borderless:
                    return FullScreenMode.FullScreenWindow;
                case GameWindowMode.Windowed:
                default:
                    return FullScreenMode.Windowed;
            }
        }
    }
}