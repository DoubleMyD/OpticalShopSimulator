using System;
using System.Globalization;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Persistence;

namespace OpticalShop.Application.UI
{
    /// <summary>
    /// Pure C# MVP presenter driving the Title Screen (UI-001).
    /// Inspects primary and `.bak` saves via ISaveStoragePort / IJsonSerializerPort,
    /// manages Continue / New Game (with overwrite confirmation) / Settings hook / Quit flows.
    /// </summary>
    public class TitleScreenPresenter
    {
        public const string DefaultSaveSlotKey = "save_slot_01";

        private readonly ITitleScreenView _view;
        private readonly ISaveStoragePort _storagePort;
        private readonly IJsonSerializerPort _serializerPort;
        private readonly Action _onStartNewGame;
        private readonly Action _onContinueGame;
        private readonly Action _onQuitGame;
        private readonly Action _onOpenSettings;
        private readonly string _slotKey;

        public bool HasValidSave { get; private set; }
        public SaveSlotMetadata CurrentSaveMetadata { get; private set; }
        public bool IsOverwriteConfirmationVisible { get; private set; }
        public TitleScreenViewModel CurrentViewModel { get; private set; }

        public TitleScreenPresenter(
            ITitleScreenView view,
            ISaveStoragePort storagePort,
            IJsonSerializerPort serializerPort,
            Action onStartNewGame,
            Action onContinueGame,
            Action onQuitGame,
            Action onOpenSettings = null,
            string slotKey = DefaultSaveSlotKey)
        {
            _view = view ?? throw new ArgumentNullException(nameof(view));
            _storagePort = storagePort;
            _serializerPort = serializerPort;
            _onStartNewGame = onStartNewGame;
            _onContinueGame = onContinueGame;
            _onQuitGame = onQuitGame;
            _onOpenSettings = onOpenSettings;
            _slotKey = string.IsNullOrWhiteSpace(slotKey) ? DefaultSaveSlotKey : slotKey;
        }

        public void Refresh()
        {
            CurrentSaveMetadata = InspectSaveSlot();
            HasValidSave = CurrentSaveMetadata != null;
            if (!HasValidSave)
            {
                IsOverwriteConfirmationVisible = false;
            }

            PushViewModel();
        }

        public void RequestContinue()
        {
            if (!HasValidSave)
                return;

            IsOverwriteConfirmationVisible = false;
            _onContinueGame?.Invoke();
        }

        public void RequestNewGame()
        {
            if (HasValidSave)
            {
                IsOverwriteConfirmationVisible = true;
                PushViewModel();
                return;
            }

            _onStartNewGame?.Invoke();
        }

        public void ConfirmNewGameOverwrite()
        {
            if (!IsOverwriteConfirmationVisible)
                return;

            IsOverwriteConfirmationVisible = false;
            PushViewModel();
            _onStartNewGame?.Invoke();
        }

        public void CancelNewGameOverwrite()
        {
            if (!IsOverwriteConfirmationVisible)
                return;

            IsOverwriteConfirmationVisible = false;
            PushViewModel();
        }

        public void RequestSettings()
        {
            if (_onOpenSettings == null)
                return;

            _onOpenSettings.Invoke();
        }

        public void RequestQuit()
        {
            _onQuitGame?.Invoke();
        }

        public bool HandleEscape()
        {
            if (IsOverwriteConfirmationVisible)
            {
                CancelNewGameOverwrite();
                return true;
            }

            return false;
        }

        private void PushViewModel()
        {
            string summary = HasValidSave && CurrentSaveMetadata != null
                ? string.Format(
                    CultureInfo.InvariantCulture,
                    UiStringKeys.TitleSaveSummaryFormat,
                    CurrentSaveMetadata.InGameDay,
                    CurrentSaveMetadata.WalletBalance,
                    CurrentSaveMetadata.ReputationLevel,
                    CurrentSaveMetadata.ReputationXP)
                : UiStringKeys.TitleNoSaveSummary;

            string statusNotice = HasValidSave && CurrentSaveMetadata != null && CurrentSaveMetadata.RecoveredFromBackup
                ? UiStringKeys.TitleBackupRecoveredNotice
                : string.Empty;

            bool settingsEnabled = _onOpenSettings != null;

            CurrentViewModel = new TitleScreenViewModel
            {
                GameTitle = UiStringKeys.TitleGameName,
                Subtitle = UiStringKeys.TitleSubtitle,
                HasValidSave = HasValidSave,
                SaveMetadata = CurrentSaveMetadata,
                SaveSummaryText = summary,
                StatusNoticeText = statusNotice,
                IsContinueEnabled = HasValidSave,
                IsSettingsEnabled = settingsEnabled,
                SettingsButtonText = settingsEnabled
                    ? UiStringKeys.TitleSettingsButton
                    : UiStringKeys.TitleSettingsComingSoonButton,
                IsOverwriteConfirmationVisible = IsOverwriteConfirmationVisible
            };

            _view.Render(CurrentViewModel);
        }

        private SaveSlotMetadata InspectSaveSlot()
        {
            if (_storagePort == null || _serializerPort == null)
                return null;

            if (_storagePort.Exists(_slotKey) && TryReadValidMetadata(fromBackup: false, out var primaryMetadata))
            {
                return primaryMetadata;
            }

            if (_storagePort.BackupExists(_slotKey) && TryReadValidMetadata(fromBackup: true, out var backupMetadata))
            {
                return backupMetadata;
            }

            return null;
        }

        private bool TryReadValidMetadata(bool fromBackup, out SaveSlotMetadata metadata)
        {
            metadata = null;
            string json;
            try
            {
                json = fromBackup ? _storagePort.LoadBackup(_slotKey) : _storagePort.Load(_slotKey);
            }
            catch
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(json))
                return false;

            GameStateSaveData saveData;
            try
            {
                saveData = _serializerPort.Deserialize<GameStateSaveData>(json);
            }
            catch
            {
                return false;
            }

            if (saveData == null || saveData.ValidateSchemaV1().IsFailure)
                return false;

            decimal balance = SaveDataFormat.ParseDecimalOrDefault(saveData.Wallet?.Balance, 0m);
            DateTime savedUtc = SaveDataFormat.ParseUtcTimestampOrDefault(saveData.SavedTimestampUtc, DateTime.UtcNow);

            metadata = new SaveSlotMetadata(
                _slotKey,
                $"Day {saveData.DayCycle.CurrentDay} - Level {saveData.Reputation.CurrentLevel}",
                saveData.DayCycle.CurrentDay,
                balance,
                saveData.Reputation.CurrentLevel,
                saveData.Reputation.CurrentXP,
                savedUtc,
                recoveredFromBackup: fromBackup,
                recoveryDiagnostic: fromBackup ? UiStringKeys.TitleBackupRecoveredNotice : string.Empty);

            return true;
        }
    }
}