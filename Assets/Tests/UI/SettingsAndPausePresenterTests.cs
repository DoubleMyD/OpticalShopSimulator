using System;
using System.Collections.Generic;
using NUnit.Framework;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UI;

namespace OpticalShop.Tests.UI
{
    [TestFixture]
    public class SettingsAndPausePresenterTests
    {
        private FakeSettingsView _settingsView;
        private FakeSettingsStorage _storage;
        private FakeSettingsApplier _applier;
        private int _settingsClosedCalls;

        [SetUp]
        public void SetUp()
        {
            _settingsView = new FakeSettingsView();
            _storage = new FakeSettingsStorage();
            _applier = new FakeSettingsApplier();
            _settingsClosedCalls = 0;
        }

        [Test]
        public void Given_NoSavedSettings_When_PresenterCreated_Then_LoadsGdd2010Defaults()
        {
            var presenter = new SettingsPresenter(_settingsView, _storage, _applier);

            Assert.IsFalse(presenter.IsOpen);
            Assert.IsNotNull(_settingsView.LastViewModel);
            Assert.IsFalse(_settingsView.LastViewModel.IsVisible);
            Assert.AreEqual(1.0f, presenter.CurrentSettings.MasterVolume, 0.0001f);
            Assert.AreEqual(1.0f, presenter.CurrentSettings.MusicVolume, 0.0001f);
            Assert.AreEqual(1.0f, presenter.CurrentSettings.SfxVolume, 0.0001f);
            Assert.AreEqual(1.0f, presenter.CurrentSettings.UiVolume, 0.0001f);
            Assert.AreEqual(1.0f, presenter.CurrentSettings.MouseSensitivity, 0.0001f);
            Assert.IsFalse(presenter.CurrentSettings.InvertYAxis);
            Assert.AreEqual(75f, presenter.CurrentSettings.FieldOfView, 0.0001f);
            Assert.AreEqual("100%", _settingsView.LastViewModel.MasterVolumeText);
            Assert.AreEqual("1.00x", _settingsView.LastViewModel.MouseSensitivityText);
            Assert.AreEqual("75 deg", _settingsView.LastViewModel.FieldOfViewText);
        }

        [Test]
        public void Given_SliderChanges_When_OutOfRangeValuesSet_Then_ClampsAppliesLiveAndSavesOnClose()
        {
            var presenter = new SettingsPresenter(_settingsView, _storage, _applier, () => _settingsClosedCalls++);
            presenter.Open();

            presenter.SetMasterVolume(1.5f);
            presenter.SetMusicVolume(-0.2f);
            presenter.SetSfxVolume(0.5f);
            presenter.SetUiVolume(0.25f);
            presenter.SetMouseSensitivity(9.0f);
            presenter.SetFieldOfView(120f);

            Assert.AreEqual(1.0f, _applier.LastApplied.MasterVolume, 0.0001f);
            Assert.AreEqual(0.0f, _applier.LastApplied.MusicVolume, 0.0001f);
            Assert.AreEqual(0.5f, _applier.LastApplied.SfxVolume, 0.0001f);
            Assert.AreEqual(0.25f, _applier.LastApplied.UiVolume, 0.0001f);
            Assert.AreEqual(3.0f, _applier.LastApplied.MouseSensitivity, 0.0001f);
            Assert.AreEqual(100f, _applier.LastApplied.FieldOfView, 0.0001f);
            Assert.AreEqual(0, _storage.SaveCount, "Continuous slider drags should defer disk save until commit/close.");

            Assert.IsTrue(presenter.HandleEscape());
            Assert.IsFalse(presenter.IsOpen);
            Assert.AreEqual(1, _storage.SaveCount);
            Assert.AreEqual(1, _settingsClosedCalls);
            Assert.AreEqual(3.0f, _storage.Stored.MouseSensitivity, 0.0001f);
            Assert.AreEqual(100f, _storage.Stored.FieldOfView, 0.0001f);
        }

        [Test]
        public void Given_DiscreteSettingsChanged_When_Updated_Then_AppliesAndPersistsImmediately()
        {
            var presenter = new SettingsPresenter(_settingsView, _storage, _applier);
            presenter.Open();

            presenter.SetInvertYAxis(true);
            presenter.SetResolutionIndex(0);
            presenter.SetWindowModeIndex((int)GameWindowMode.Windowed);
            presenter.SetVSyncEnabled(false);
            presenter.SetQualityPresetIndex((int)GraphicsQualityPreset.Low);

            Assert.AreEqual(5, _storage.SaveCount);
            Assert.IsTrue(_storage.Stored.InvertYAxis);
            Assert.AreEqual(1280, _storage.Stored.ResolutionWidth);
            Assert.AreEqual(720, _storage.Stored.ResolutionHeight);
            Assert.AreEqual(GameWindowMode.Windowed, _storage.Stored.WindowMode);
            Assert.IsFalse(_storage.Stored.VSyncEnabled);
            Assert.AreEqual(GraphicsQualityPreset.Low, _storage.Stored.QualityPreset);
        }

        [Test]
        public void Given_ModifiedSettings_When_ResetToDefaults_Then_RestoresDefaultsAndSaves()
        {
            var presenter = new SettingsPresenter(_settingsView, _storage, _applier);
            presenter.Open();

            presenter.SetMasterVolume(0.2f);
            presenter.SetMouseSensitivity(2.5f);
            presenter.SetInvertYAxis(true);
            presenter.SetFieldOfView(95f);
            presenter.SetVSyncEnabled(false);
            presenter.SetQualityPresetIndex((int)GraphicsQualityPreset.Low);

            presenter.ResetToDefaults();

            var s = presenter.CurrentSettings;
            Assert.AreEqual(1.0f, s.MasterVolume, 0.0001f);
            Assert.AreEqual(1.0f, s.MouseSensitivity, 0.0001f);
            Assert.IsFalse(s.InvertYAxis);
            Assert.AreEqual(75f, s.FieldOfView, 0.0001f);
            Assert.IsTrue(s.VSyncEnabled);
            Assert.AreEqual(GraphicsQualityPreset.High, s.QualityPreset);
            Assert.AreEqual(1920, s.ResolutionWidth);
            Assert.AreEqual(1080, s.ResolutionHeight);
            Assert.AreEqual(s.FieldOfView, _storage.Stored.FieldOfView, 0.0001f);
        }

        [Test]
        public void Given_ClosedSettings_When_HandleEscape_Then_ReturnsFalseWithoutClosingCallback()
        {
            var presenter = new SettingsPresenter(_settingsView, _storage, _applier, () => _settingsClosedCalls++);

            Assert.IsFalse(presenter.HandleEscape());
            Assert.AreEqual(0, _settingsClosedCalls);
        }

        [Test]
        public void Given_PauseMenuOpen_When_SettingsOpenedAndClosed_Then_HidesPauseAndRestoresOnClose()
        {
            var pauseView = new FakePauseMenuView();
            int openSettingsCalls = 0;
            int resumeCalls = 0;

            var presenter = new PauseMenuPresenter(
                pauseView,
                onResumeRequested: () => resumeCalls++,
                onQuitConfirmed: () => { },
                onOpenSettingsRequested: () => openSettingsCalls++);

            presenter.SetVisible(true);
            Assert.IsTrue(pauseView.LastViewModel.IsOverlayVisible);
            Assert.IsTrue(pauseView.LastViewModel.IsMainPanelVisible);
            Assert.IsTrue(pauseView.LastViewModel.IsSettingsButtonEnabled);

            presenter.RequestOpenSettings();
            Assert.AreEqual(1, openSettingsCalls);
            Assert.IsTrue(presenter.IsSettingsOpen);
            Assert.IsFalse(pauseView.LastViewModel.IsOverlayVisible, "Pause panel should hide while Settings overlay is active.");
            Assert.IsFalse(presenter.HandleEscape(), "PauseMenuPresenter must let Settings handle [Esc] while Settings is open.");
            Assert.AreEqual(0, resumeCalls);

            presenter.NotifySettingsClosed();
            Assert.IsFalse(presenter.IsSettingsOpen);
            Assert.IsTrue(pauseView.LastViewModel.IsOverlayVisible);
            Assert.IsTrue(pauseView.LastViewModel.IsMainPanelVisible);
        }

        [Test]
        public void Given_PauseQuitConfirmationOpen_When_EscapePressed_Then_CancelsConfirmationBeforeResuming()
        {
            var pauseView = new FakePauseMenuView();
            int resumeCalls = 0;
            int quitCalls = 0;

            var presenter = new PauseMenuPresenter(
                pauseView,
                onResumeRequested: () => resumeCalls++,
                onQuitConfirmed: () => quitCalls++);

            presenter.SetVisible(true);
            presenter.ShowQuitConfirmation();

            Assert.IsTrue(presenter.IsQuitConfirmationVisible);
            Assert.IsTrue(pauseView.LastViewModel.IsQuitConfirmationVisible);
            Assert.IsFalse(pauseView.LastViewModel.IsMainPanelVisible);

            Assert.IsTrue(presenter.HandleEscape());
            Assert.IsFalse(presenter.IsQuitConfirmationVisible);
            Assert.AreEqual(0, resumeCalls);
            Assert.AreEqual(0, quitCalls);

            Assert.IsTrue(presenter.HandleEscape());
            Assert.AreEqual(1, resumeCalls);
        }

        [Test]
        public void Given_PauseSkipGuidedPromptsToggled_When_ChangedAndQuitConfirmed_Then_UpdatesFlagAndInvokesQuit()
        {
            var pauseView = new FakePauseMenuView();
            bool skipGuided = false;
            int quitCalls = 0;

            var presenter = new PauseMenuPresenter(
                pauseView,
                onResumeRequested: () => { },
                onQuitConfirmed: () => quitCalls++,
                getSkipGuidedPrompts: () => skipGuided,
                setSkipGuidedPrompts: v => skipGuided = v);

            presenter.SetVisible(true);
            presenter.SetSkipGuidedPrompts(true);

            Assert.IsTrue(skipGuided);
            Assert.IsTrue(pauseView.LastViewModel.SkipGuidedPrompts);

            presenter.ShowQuitConfirmation();
            presenter.ConfirmQuitWithoutSaving();

            Assert.AreEqual(1, quitCalls);
            Assert.IsFalse(presenter.IsVisible);
        }

        private sealed class FakeSettingsView : ISettingsView
        {
            public SettingsViewModel LastViewModel { get; private set; }
            public void Render(SettingsViewModel viewModel) => LastViewModel = viewModel;
        }

        private sealed class FakePauseMenuView : IPauseMenuView
        {
            public PauseMenuViewModel LastViewModel { get; private set; }
            public void Render(PauseMenuViewModel viewModel) => LastViewModel = viewModel;
        }

        private sealed class FakeSettingsStorage : IGameSettingsStoragePort
        {
            public GameSettingsData Stored;
            public int SaveCount { get; private set; }

            public GameSettingsData Load() => Stored?.Clone();

            public void Save(GameSettingsData settings)
            {
                SaveCount++;
                Stored = settings?.Clone();
            }
        }

        private sealed class FakeSettingsApplier : IGameSettingsApplier
        {
            public GameSettingsData LastApplied { get; private set; }

            public IReadOnlyList<ResolutionOption> GetSupportedResolutions() => new[]
            {
                new ResolutionOption(1280, 720),
                new ResolutionOption(1920, 1080)
            };

            public ResolutionOption GetCurrentResolution() => new ResolutionOption(1920, 1080);

            public void Apply(GameSettingsData settings) => LastApplied = settings?.Clone();
        }
    }
}