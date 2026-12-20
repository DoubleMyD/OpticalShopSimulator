using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.Persistence;
using OpticalShop.Adapters.Settings;
using OpticalShop.Adapters.UI;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace OpticalShop.PlayMode.Tests
{
    public class SettingsAndPauseSplitPlayModeTests
    {
        private string _tempDir;
        private int _originalVSync;
        private int _originalQuality;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.timeScale = 1f;
            SessionLaunchContext.Reset();
            _originalVSync = QualitySettings.vSyncCount;
            _originalQuality = QualitySettings.GetQualityLevel();
            _tempDir = Path.Combine(Path.GetTempPath(), "OpticalShop_UI002_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            SessionLaunchContext.Reset();
            QualitySettings.vSyncCount = _originalVSync;
            QualitySettings.SetQualityLevel(_originalQuality, applyExpensiveChanges: false);

            if (!string.IsNullOrEmpty(_tempDir) && Directory.Exists(_tempDir))
            {
                try { Directory.Delete(_tempDir, recursive: true); } catch { }
            }

            yield return null;
        }

        private IEnumerator LoadSceneAndWait(string sceneName)
        {
            var op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            Assert.IsNotNull(op, $"Scene '{sceneName}' must be enabled in Build Settings.");
            while (!op.isDone)
                yield return null;

            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Given_TitleScreen_When_SettingsOpenedModifiedAndClosedWithEscape_Then_PersistsToIsolatedSettingsJson()
        {
            yield return LoadSceneAndWait(SessionLaunchContext.TitleScreenSceneName);

            var title = UnityEngine.Object.FindAnyObjectByType<TitleScreenViewAdapter>();
            var settings = UnityEngine.Object.FindAnyObjectByType<SettingsViewAdapter>();
            Assert.IsNotNull(title);
            Assert.IsNotNull(settings, "SettingsUIDocument with SettingsViewAdapter must exist in TitleScreen.unity.");

            var settingsDoc = settings.GetComponent<UIDocument>();
            Assert.GreaterOrEqual(settingsDoc.sortingOrder, 110f);

            var isolatedStorage = new LocalLowGameSettingsStorageAdapter(_tempDir);
            settings.ConfigureDependencies(
                isolatedStorage,
                new UnityGameSettingsApplier(settings.AudioMixer, applyDisplaySettings: false),
                applyImmediately: false);
            yield return null;

            title.Presenter.RequestSettings();
            yield return null;

            Assert.IsTrue(settings.IsOpen);
            var overlay = settingsDoc.rootVisualElement.Q<VisualElement>("settings-overlay");
            Assert.IsNotNull(overlay);
            Assert.IsFalse(overlay.ClassListContains(UIConstants.HiddenClass));

            settings.Presenter.SetMouseSensitivity(1.9f);
            settings.Presenter.SetInvertYAxis(true);
            settings.Presenter.SetFieldOfView(86f);

            Assert.IsTrue(settings.HandleEscape());
            yield return null;

            Assert.IsFalse(settings.IsOpen);
            Assert.IsTrue(overlay.ClassListContains(UIConstants.HiddenClass));

            var persisted = isolatedStorage.Load();
            Assert.AreEqual(1.9f, persisted.MouseSensitivity, 0.001f);
            Assert.IsTrue(persisted.InvertYAxis);
            Assert.AreEqual(86f, persisted.FieldOfView, 0.001f);
        }

        [UnityTest]
        public IEnumerator Given_OpticalShop_When_PausedAndSettingsOpened_Then_PreservesHudSortOrderAndStacksEscapeLifo()
        {
            yield return LoadSceneAndWait(SessionLaunchContext.GameplaySceneName);

            var gcr = GameCompositionRoot.Instance;
            var hud = UnityEngine.Object.FindAnyObjectByType<FpsHudViewAdapter>();
            var pause = UnityEngine.Object.FindAnyObjectByType<PauseMenuViewAdapter>();
            var settings = UnityEngine.Object.FindAnyObjectByType<SettingsViewAdapter>();

            Assert.IsNotNull(gcr);
            Assert.IsNotNull(hud);
            Assert.IsNotNull(pause, "PauseMenuUIDocument with PauseMenuViewAdapter must exist in OpticalShop.unity.");
            Assert.IsNotNull(settings, "SettingsUIDocument with SettingsViewAdapter must exist in OpticalShop.unity.");

            var hudDoc = hud.GetComponent<UIDocument>();
            var pauseDoc = pause.GetComponent<UIDocument>();
            var settingsDoc = settings.GetComponent<UIDocument>();

            Assert.AreEqual(10f, hudDoc.sortingOrder, "GameHudUIDocument must stay at Sort Order 10.");
            Assert.IsNull(hudDoc.rootVisualElement.Q<VisualElement>("pause-menu-overlay"),
                "GameHUD.uxml must no longer contain pause-menu-overlay after Pause Split.");
            Assert.AreEqual(100f, pauseDoc.sortingOrder, "PauseMenuUIDocument must render at Sort Order 100 above stations (20).");
            Assert.GreaterOrEqual(settingsDoc.sortingOrder, 110f, "SettingsUIDocument must render above PauseMenuUIDocument.");

            var isolatedStorage = new LocalLowGameSettingsStorageAdapter(_tempDir);
            settings.ConfigureDependencies(
                isolatedStorage,
                new UnityGameSettingsApplier(settings.AudioMixer, applyDisplaySettings: false),
                applyImmediately: false);

            // 1. Open Pause -> HUD sortingOrder stays untouched at 10
            gcr.SetPaused(true);
            yield return null;

            Assert.IsTrue(gcr.IsPaused);
            Assert.IsTrue(pause.IsPauseMenuVisible);
            Assert.IsTrue(hud.IsPauseMenuVisible, "FpsHudViewAdapter forwarding facade must preserve parity.");
            Assert.AreEqual(10f, hudDoc.sortingOrder, "Pause must not mutate GameHudUIDocument.sortingOrder in C#.");
            Assert.AreEqual(0f, Time.timeScale);

            // 2. Open Settings from Pause -> Pause overlay hides while Settings opens on top
            pause.OpenSettings();
            yield return null;

            Assert.IsTrue(settings.IsOpen);
            Assert.IsTrue(pause.IsSettingsOpen);

            // 3. First [Esc] closes Settings ONLY and returns to Pause Menu
            gcr.HandleEscapePressed();
            yield return null;

            Assert.IsFalse(settings.IsOpen);
            Assert.IsTrue(gcr.IsPaused);
            Assert.IsTrue(pause.IsPauseMenuVisible);
            Assert.IsFalse(pause.IsSettingsOpen);

            // 4. Second [Esc] resumes gameplay cleanly
            gcr.HandleEscapePressed();
            yield return null;

            Assert.IsFalse(gcr.IsPaused);
            Assert.IsFalse(pause.IsPauseMenuVisible);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator Given_OpticalShop_When_SettingsChangedAndReset_Then_AppliesLiveToMixerPlayerAndCameraFov()
        {
            yield return LoadSceneAndWait(SessionLaunchContext.GameplaySceneName);

            var settings = UnityEngine.Object.FindAnyObjectByType<SettingsViewAdapter>();
            var player = UnityEngine.Object.FindAnyObjectByType<CPlayerController>();
            Assert.IsNotNull(settings);
            Assert.IsNotNull(player);
            Assert.IsNotNull(settings.AudioMixer, "DefaultMixer.mixer must be assigned on SettingsViewAdapter.");

            var isolatedStorage = new LocalLowGameSettingsStorageAdapter(_tempDir);
            settings.ConfigureDependencies(
                isolatedStorage,
                new UnityGameSettingsApplier(settings.AudioMixer, applyDisplaySettings: false),
                applyImmediately: true);
            yield return null;

            try
            {
                settings.Presenter.Open();
                settings.Presenter.SetMasterVolume(0.5f);
                settings.Presenter.SetMouseSensitivity(2.25f);
                settings.Presenter.SetInvertYAxis(true);
                settings.Presenter.SetFieldOfView(88f);
                settings.Presenter.Close();

                yield return null;
                yield return null;

                Assert.AreEqual(2.25f, player.RotationSpeed, 0.001f);
                Assert.IsTrue(player.InvertYAxis);

                Assert.IsTrue(settings.AudioMixer.GetFloat(UnityGameSettingsApplier.MasterVolumeParam, out float masterDb));
                Assert.AreEqual(UnityGameSettingsApplier.LinearToDecibels(0.5f), masterDb, 0.05f);

                if (Camera.main != null)
                {
                    Assert.AreEqual(88f, Camera.main.fieldOfView, 0.5f);
                }

                // Reset back to GDD defaults
                settings.Presenter.ResetToDefaults();
                yield return null;
                yield return null;

                Assert.AreEqual(1.0f, player.RotationSpeed, 0.001f);
                Assert.IsFalse(player.InvertYAxis);
                Assert.IsTrue(settings.AudioMixer.GetFloat(UnityGameSettingsApplier.MasterVolumeParam, out float resetDb));
                Assert.AreEqual(0f, resetDb, 0.05f);

                if (Camera.main != null)
                {
                    Assert.AreEqual(75f, Camera.main.fieldOfView, 0.5f);
                }
            }
            finally
            {
                settings.Presenter.ResetToDefaults();
            }
        }
    }
}