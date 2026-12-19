using System;
using System.Collections.Generic;
using NUnit.Framework;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UI;
using OpticalShop.Domain.Persistence;

namespace OpticalShop.Tests.UI
{
    [TestFixture]
    public class TitleScreenPresenterTests
    {
        private FakeTitleScreenView _view;
        private FakeSaveStoragePort _storage;
        private FakeJsonSerializerPort _serializer;

        private int _newGameCalls;
        private int _continueCalls;
        private int _quitCalls;
        private int _settingsCalls;

        [SetUp]
        public void SetUp()
        {
            _view = new FakeTitleScreenView();
            _storage = new FakeSaveStoragePort();
            _serializer = new FakeJsonSerializerPort();
            _newGameCalls = 0;
            _continueCalls = 0;
            _quitCalls = 0;
            _settingsCalls = 0;
        }

        [Test]
        public void Given_NoSavePresent_When_Refreshed_Then_ContinueDisabledAndNewGameStartsImmediately()
        {
            var presenter = CreatePresenter(includeSettingsHook: false);

            presenter.Refresh();

            Assert.IsFalse(presenter.HasValidSave);
            Assert.IsNotNull(_view.LastViewModel);
            Assert.IsFalse(_view.LastViewModel.IsContinueEnabled);
            Assert.IsFalse(_view.LastViewModel.IsSettingsEnabled);
            Assert.AreEqual(UiStringKeys.TitleNoSaveSummary, _view.LastViewModel.SaveSummaryText);
            Assert.AreEqual(UiStringKeys.TitleSettingsComingSoonButton, _view.LastViewModel.SettingsButtonText);
            Assert.IsFalse(_view.LastViewModel.IsOverwriteConfirmationVisible);

            presenter.RequestContinue();
            Assert.AreEqual(0, _continueCalls, "Continue must be a no-op when no valid save exists.");

            presenter.RequestNewGame();
            Assert.IsFalse(presenter.IsOverwriteConfirmationVisible);
            Assert.AreEqual(1, _newGameCalls, "New Game must start immediately when no save exists.");
        }

        [Test]
        public void Given_ValidPrimarySave_When_Refreshed_Then_ContinueEnabledWithSummaryAndNewGameOpensOverwriteConfirmation()
        {
            var saveData = CreateValidSaveData(day: 4, balance: "615.50", repLevel: 3, repXp: 275);
            _serializer.Register("valid_primary", saveData);
            _storage.PrimaryPayloads[TitleScreenPresenter.DefaultSaveSlotKey] = "valid_primary";

            var presenter = CreatePresenter();
            presenter.Refresh();

            Assert.IsTrue(presenter.HasValidSave);
            Assert.IsTrue(_view.LastViewModel.IsContinueEnabled);
            StringAssert.Contains("Day 4", _view.LastViewModel.SaveSummaryText);
            StringAssert.Contains("$615.50", _view.LastViewModel.SaveSummaryText);
            StringAssert.Contains("Rep Lv. 3 (275 XP)", _view.LastViewModel.SaveSummaryText);
            Assert.IsEmpty(_view.LastViewModel.StatusNoticeText);

            presenter.RequestNewGame();
            Assert.IsTrue(presenter.IsOverwriteConfirmationVisible);
            Assert.IsTrue(_view.LastViewModel.IsOverwriteConfirmationVisible);
            Assert.AreEqual(0, _newGameCalls, "New Game must wait for overwrite confirmation when a save exists.");
        }

        [Test]
        public void Given_OverwriteConfirmationOpen_When_CancelledOrEscapePressed_Then_ClosesConfirmationWithoutStartingNewGame()
        {
            var saveData = CreateValidSaveData(day: 2, balance: "340.00", repLevel: 1, repXp: 40);
            _serializer.Register("valid_primary", saveData);
            _storage.PrimaryPayloads[TitleScreenPresenter.DefaultSaveSlotKey] = "valid_primary";

            var presenter = CreatePresenter();
            presenter.Refresh();

            presenter.RequestNewGame();
            Assert.IsTrue(presenter.IsOverwriteConfirmationVisible);

            presenter.CancelNewGameOverwrite();
            Assert.IsFalse(presenter.IsOverwriteConfirmationVisible);
            Assert.AreEqual(0, _newGameCalls);

            presenter.RequestNewGame();
            Assert.IsTrue(presenter.HandleEscape(), "Escape must consume and close the overwrite confirmation.");
            Assert.IsFalse(presenter.IsOverwriteConfirmationVisible);
            Assert.IsFalse(presenter.HandleEscape(), "Second Escape with no overlay open must return false.");
            Assert.AreEqual(0, _newGameCalls);
        }

        [Test]
        public void Given_OverwriteConfirmationOpen_When_Confirmed_Then_ClosesConfirmationAndTriggersNewGame()
        {
            var saveData = CreateValidSaveData(day: 5, balance: "900.00", repLevel: 4, repXp: 510);
            _serializer.Register("valid_primary", saveData);
            _storage.PrimaryPayloads[TitleScreenPresenter.DefaultSaveSlotKey] = "valid_primary";

            var presenter = CreatePresenter();
            presenter.Refresh();
            presenter.RequestNewGame();
            Assert.IsTrue(presenter.IsOverwriteConfirmationVisible);

            presenter.ConfirmNewGameOverwrite();

            Assert.IsFalse(presenter.IsOverwriteConfirmationVisible);
            Assert.IsFalse(_view.LastViewModel.IsOverwriteConfirmationVisible);
            Assert.AreEqual(1, _newGameCalls);
        }

        [Test]
        public void Given_CorruptPrimaryAndValidBackup_When_Refreshed_Then_ContinueEnabledWithBackupNotice()
        {
            var backupSave = CreateValidSaveData(day: 3, balance: "480.25", repLevel: 2, repXp: 120);
            _serializer.Register("valid_backup", backupSave);
            _storage.PrimaryPayloads[TitleScreenPresenter.DefaultSaveSlotKey] = "corrupt_json";
            _storage.BackupPayloads[TitleScreenPresenter.DefaultSaveSlotKey] = "valid_backup";

            var presenter = CreatePresenter();
            presenter.Refresh();

            Assert.IsTrue(presenter.HasValidSave);
            Assert.IsNotNull(presenter.CurrentSaveMetadata);
            Assert.IsTrue(presenter.CurrentSaveMetadata.RecoveredFromBackup);
            Assert.AreEqual(3, presenter.CurrentSaveMetadata.InGameDay);
            Assert.AreEqual(UiStringKeys.TitleBackupRecoveredNotice, _view.LastViewModel.StatusNoticeText);
        }

        [Test]
        public void Given_ValidSave_When_ContinueOrSettingsOrQuitRequested_Then_InvokesExpectedCallbacks()
        {
            var saveData = CreateValidSaveData(day: 2, balance: "310.00", repLevel: 1, repXp: 35);
            _serializer.Register("valid_primary", saveData);
            _storage.PrimaryPayloads[TitleScreenPresenter.DefaultSaveSlotKey] = "valid_primary";

            var presenter = CreatePresenter(includeSettingsHook: true);
            presenter.Refresh();

            Assert.IsTrue(_view.LastViewModel.IsSettingsEnabled);
            Assert.AreEqual(UiStringKeys.TitleSettingsButton, _view.LastViewModel.SettingsButtonText);

            presenter.RequestContinue();
            presenter.RequestSettings();
            presenter.RequestQuit();

            Assert.AreEqual(1, _continueCalls);
            Assert.AreEqual(1, _settingsCalls);
            Assert.AreEqual(1, _quitCalls);
        }

        private TitleScreenPresenter CreatePresenter(bool includeSettingsHook = false)
        {
            return new TitleScreenPresenter(
                _view,
                _storage,
                _serializer,
                onStartNewGame: () => _newGameCalls++,
                onContinueGame: () => _continueCalls++,
                onQuitGame: () => _quitCalls++,
                onOpenSettings: includeSettingsHook ? () => _settingsCalls++ : (Action)null);
        }

        private static GameStateSaveData CreateValidSaveData(int day, string balance, int repLevel, int repXp)
        {
            var data = GameStateSaveData.CreateDefault(TitleScreenPresenter.DefaultSaveSlotKey);
            data.DayCycle.CurrentDay = day;
            data.Wallet.Balance = balance;
            data.Wallet.OutstandingCreditDebt = "0.00";
            data.Reputation.CurrentLevel = repLevel;
            data.Reputation.CurrentXP = repXp;
            data.Reputation.PendingLevel = repLevel;
            data.CutterHeads.InstalledHead = new TestinaHeadSaveData { HeadType = "Steel", UsesRemaining = 15 };
            data.RivalShop.Vitality = 100f;
            return data;
        }

        private sealed class FakeTitleScreenView : ITitleScreenView
        {
            public TitleScreenViewModel LastViewModel { get; private set; }
            public int RenderCount { get; private set; }

            public void Render(TitleScreenViewModel viewModel)
            {
                LastViewModel = viewModel;
                RenderCount++;
            }
        }

        private sealed class FakeSaveStoragePort : ISaveStoragePort
        {
            public readonly Dictionary<string, string> PrimaryPayloads = new Dictionary<string, string>();
            public readonly Dictionary<string, string> BackupPayloads = new Dictionary<string, string>();

            public void SaveAtomic(string slotKey, string payload) => PrimaryPayloads[slotKey] = payload;
            public string Load(string slotKey) => PrimaryPayloads[slotKey];
            public bool Exists(string slotKey) => PrimaryPayloads.ContainsKey(slotKey);
            public bool BackupExists(string slotKey) => BackupPayloads.ContainsKey(slotKey);
            public string LoadBackup(string slotKey) => BackupPayloads[slotKey];
            public void Delete(string slotKey)
            {
                PrimaryPayloads.Remove(slotKey);
                BackupPayloads.Remove(slotKey);
            }

            public IReadOnlyList<SaveSlotMetadata> GetAvailableSlots() => Array.Empty<SaveSlotMetadata>();
        }

        private sealed class FakeJsonSerializerPort : IJsonSerializerPort
        {
            private readonly Dictionary<string, object> _objects = new Dictionary<string, object>();

            public void Register(string token, object value) => _objects[token] = value;

            public string Serialize<T>(T obj) => throw new NotSupportedException();

            public T Deserialize<T>(string json)
            {
                if (!_objects.TryGetValue(json, out var value))
                    throw new InvalidOperationException("Corrupt payload.");

                return (T)value;
            }
        }
    }
}