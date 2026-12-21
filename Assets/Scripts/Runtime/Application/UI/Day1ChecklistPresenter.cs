using System;
using System.Collections.Generic;
using System.Globalization;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Stations.CashRegister;

namespace OpticalShop.Application.UI
{
    /// <summary>
    /// Pure C# MVP presenter driving the optional, non-intrusive Day 1 Guided Checklist HUD (GDD §2.1, UI-004).
    /// Persists step completion into ShopProgressionState.Day1TutorialFlags, responds immediately to
    /// SkipGuidedPrompts toggles without altering scripted Day 1 customers, and hides cleanly from Day 2 onward.
    /// </summary>
    public class Day1ChecklistPresenter
    {
        public const int MaxVisibleItems = 4;

        private readonly IDay1ChecklistView _view;
        private readonly IDayCycleRepository _dayCycleRepository;
        private readonly IShopProgressionRepository _progressionRepository;
        private readonly IInventoryService _inventoryService;
        private readonly IWalletRepository _walletRepository;

        private int _lastSeenRepairTxCount;

        public Day1ChecklistViewModel CurrentViewModel { get; private set; }
        public bool IsVisible => CurrentViewModel != null && CurrentViewModel.IsVisible;

        public Day1ChecklistPresenter(
            IDay1ChecklistView view,
            IDayCycleRepository dayCycleRepository,
            IShopProgressionRepository progressionRepository,
            IInventoryService inventoryService = null,
            IWalletRepository walletRepository = null)
        {
            _view = view ?? throw new ArgumentNullException(nameof(view));
            _dayCycleRepository = dayCycleRepository ?? throw new ArgumentNullException(nameof(dayCycleRepository));
            _progressionRepository = progressionRepository ?? throw new ArgumentNullException(nameof(progressionRepository));
            _inventoryService = inventoryService;
            _walletRepository = walletRepository;

            SyncWalletBaselines();
            Refresh();
        }

        public void Refresh()
        {
            ReconcileStateFlags();
            PushViewModel();
        }

        public void HandleGameLoaded()
        {
            SyncWalletBaselines();
            Refresh();
        }

        public void NotifyStockChanged()
        {
            Refresh();
        }

        public void NotifySkipGuidedPromptsChanged()
        {
            PushViewModel();
        }

        public void NotifyPhaseChanged(DayPhase newPhase, int dayNumber)
        {
            if (dayNumber == 1)
            {
                if (newPhase == DayPhase.Open)
                {
                    MarkFlagCompleted(Day1TutorialFlagKeys.OpenShop);
                }
                else if (newPhase == DayPhase.Night)
                {
                    MarkFlagCompleted(Day1TutorialFlagKeys.OpenShop);
                    MarkFlagCompleted(Day1TutorialFlagKeys.FinishShift);
                }
            }
            else if (dayNumber > 1)
            {
                MarkFlagCompleted(Day1TutorialFlagKeys.SleepSave);
            }

            Refresh();
        }

        public void NotifyDayAdvanced(int newDay)
        {
            if (newDay >= 2)
            {
                MarkFlagCompleted(Day1TutorialFlagKeys.SleepSave);
            }

            SyncWalletBaselines();
            Refresh();
        }

        public void NotifyLaptopOpened()
        {
            var dayCycle = _dayCycleRepository.GetDayCycle();
            if (dayCycle != null && dayCycle.CurrentDay == 1)
            {
                MarkFlagCompleted(Day1TutorialFlagKeys.InspectLaptop);
            }

            PushViewModel();
        }

        public void NotifyLaptopTabSelected(LaptopTab tab)
        {
            var dayCycle = _dayCycleRepository.GetDayCycle();
            if (dayCycle != null && dayCycle.CurrentDay == 1)
            {
                MarkFlagCompleted(Day1TutorialFlagKeys.InspectLaptop);

                if (dayCycle.CurrentPhase == DayPhase.Night && tab == LaptopTab.FinancialReports)
                {
                    MarkFlagCompleted(Day1TutorialFlagKeys.ReviewReport);
                }
            }

            PushViewModel();
        }

        public void NotifySaleCompleted(SaleCompletedDomainEvent evt)
        {
            var dayCycle = _dayCycleRepository.GetDayCycle();
            if (dayCycle == null || dayCycle.CurrentDay != 1)
            {
                SyncWalletBaselines();
                PushViewModel();
                return;
            }

            int currentRepairCount = CountPositiveWalletTransactions(TransactionType.RepairFee);
            bool isNewRepair = currentRepairCount > _lastSeenRepairTxCount;
            _lastSeenRepairTxCount = currentRepairCount;

            if (isNewRepair)
            {
                MarkFlagCompleted(Day1TutorialFlagKeys.ServeRepair);
            }
            else if (evt != null)
            {
                if (evt.Channel == PaymentChannel.Cash)
                {
                    MarkFlagCompleted(Day1TutorialFlagKeys.ServeCashOptical);
                }
                else if (evt.Channel == PaymentChannel.ContactlessPOS)
                {
                    MarkFlagCompleted(Day1TutorialFlagKeys.ServePosImpulse);
                }
            }

            Refresh();
        }

        public void NotifyRepairServed()
        {
            var dayCycle = _dayCycleRepository.GetDayCycle();
            if (dayCycle != null && dayCycle.CurrentDay == 1)
            {
                MarkFlagCompleted(Day1TutorialFlagKeys.ServeRepair);
            }

            SyncWalletBaselines();
            PushViewModel();
        }

        public void NotifyOpticalSaleServed(PaymentChannel channel)
        {
            var dayCycle = _dayCycleRepository.GetDayCycle();
            if (dayCycle != null && dayCycle.CurrentDay == 1)
            {
                if (channel == PaymentChannel.Cash)
                {
                    MarkFlagCompleted(Day1TutorialFlagKeys.ServeCashOptical);
                }
                else if (channel == PaymentChannel.ContactlessPOS)
                {
                    MarkFlagCompleted(Day1TutorialFlagKeys.ServePosImpulse);
                }
            }

            SyncWalletBaselines();
            PushViewModel();
        }

        private void ReconcileStateFlags()
        {
            var dayCycle = _dayCycleRepository.GetDayCycle();
            var progression = _progressionRepository.GetProgression();
            if (dayCycle == null || progression == null)
                return;

            bool dirty = false;

            if (dayCycle.CurrentDay > 1)
            {
                dirty |= SetFlagIfUnset(progression, Day1TutorialFlagKeys.SleepSave);
                if (dirty)
                {
                    _progressionRepository.SaveProgression(progression);
                }
                return;
            }

            if (dayCycle.CurrentDay != 1)
                return;

            if (_inventoryService != null)
            {
                bool hasStarterFrameOnShelf = _inventoryService.GetShelfQuantity(InventoryPoolRules.DAY1_STARTER_FRAME_ID) > 0;
                bool hasStarterLensOnShelf = _inventoryService.GetShelfQuantity(InventoryPoolRules.DAY1_STARTER_LENS_ID) > 0;
                if (hasStarterFrameOnShelf && hasStarterLensOnShelf)
                {
                    dirty |= SetFlagIfUnset(progression, Day1TutorialFlagKeys.StockShelves);
                }

                if (_inventoryService.GetImpulseRackQuantity(InventoryPoolRules.DAY1_STARTER_ACCESSORY_ID) > 0)
                {
                    dirty |= SetFlagIfUnset(progression, Day1TutorialFlagKeys.StockImpulse);
                }
            }

            if (dayCycle.CurrentPhase == DayPhase.Open)
            {
                dirty |= SetFlagIfUnset(progression, Day1TutorialFlagKeys.OpenShop);
            }
            else if (dayCycle.CurrentPhase == DayPhase.Night)
            {
                dirty |= SetFlagIfUnset(progression, Day1TutorialFlagKeys.OpenShop);
                dirty |= SetFlagIfUnset(progression, Day1TutorialFlagKeys.FinishShift);
            }

            int repairTxCount = CountPositiveWalletTransactions(TransactionType.RepairFee);
            if (repairTxCount > 0)
            {
                dirty |= SetFlagIfUnset(progression, Day1TutorialFlagKeys.ServeRepair);
            }

            if (dirty)
            {
                _progressionRepository.SaveProgression(progression);
            }
        }

        private void PushViewModel()
        {
            var dayCycle = _dayCycleRepository.GetDayCycle();
            var progression = _progressionRepository.GetProgression();

            bool isDay1 = dayCycle != null && dayCycle.CurrentDay == 1;
            bool skipGuided = progression != null && progression.SkipGuidedPrompts;

            int totalCompleted = CountCompletedFlags(progression);
            int totalSteps = Day1TutorialFlagKeys.AllKeys.Length;
            bool allCompleted = totalCompleted >= totalSteps;
            bool isVisible = isDay1 && !skipGuided && !allCompleted;

            var items = isVisible && dayCycle != null
                ? BuildPhaseItems(dayCycle.CurrentPhase, progression)
                : new List<Day1ChecklistItemViewModel>(0);

            string phaseBadge = dayCycle != null ? GetPhaseBadgeText(dayCycle.CurrentPhase) : string.Empty;

            CurrentViewModel = new Day1ChecklistViewModel
            {
                IsVisible = isVisible,
                HeaderTitle = UiStringKeys.Day1ChecklistTitle,
                PhaseBadgeText = phaseBadge,
                ProgressText = string.Format(
                    CultureInfo.InvariantCulture,
                    UiStringKeys.Day1ChecklistProgressFormat,
                    totalCompleted,
                    totalSteps),
                FooterHintText = UiStringKeys.Day1ChecklistFooterHint,
                CompletedCount = totalCompleted,
                TotalCount = totalSteps,
                Items = items
            };

            _view.Render(CurrentViewModel);
        }

        private static List<Day1ChecklistItemViewModel> BuildPhaseItems(DayPhase phase, ShopProgressionState progression)
        {
            var definitions = GetPhaseStepDefinitions(phase);
            var list = new List<Day1ChecklistItemViewModel>(definitions.Length);
            bool assignedCurrent = false;

            for (int i = 0; i < definitions.Length; i++)
            {
                string key = definitions[i].flagKey;
                bool completed = progression != null && progression.GetTutorialFlag(key);
                bool isCurrent = !completed && !assignedCurrent;
                if (isCurrent)
                {
                    assignedCurrent = true;
                }

                list.Add(new Day1ChecklistItemViewModel
                {
                    FlagKey = key,
                    Text = definitions[i].label,
                    IsCompleted = completed,
                    IsCurrent = isCurrent
                });
            }

            return list;
        }

        private static (string flagKey, string label)[] GetPhaseStepDefinitions(DayPhase phase)
        {
            switch (phase)
            {
                case DayPhase.Open:
                    return new[]
                    {
                        (Day1TutorialFlagKeys.ServeRepair, UiStringKeys.Day1StepServeRepair),
                        (Day1TutorialFlagKeys.ServeCashOptical, UiStringKeys.Day1StepServeCashOptical),
                        (Day1TutorialFlagKeys.ServePosImpulse, UiStringKeys.Day1StepServePosImpulse),
                        (Day1TutorialFlagKeys.FinishShift, UiStringKeys.Day1StepFinishShift)
                    };
                case DayPhase.Night:
                    return new[]
                    {
                        (Day1TutorialFlagKeys.ReviewReport, UiStringKeys.Day1StepReviewReport),
                        (Day1TutorialFlagKeys.SleepSave, UiStringKeys.Day1StepSleepSave)
                    };
                default:
                    return new[]
                    {
                        (Day1TutorialFlagKeys.StockShelves, UiStringKeys.Day1StepStockShelves),
                        (Day1TutorialFlagKeys.StockImpulse, UiStringKeys.Day1StepStockImpulse),
                        (Day1TutorialFlagKeys.InspectLaptop, UiStringKeys.Day1StepInspectLaptop),
                        (Day1TutorialFlagKeys.OpenShop, UiStringKeys.Day1StepOpenShop)
                    };
            }
        }

        private static string GetPhaseBadgeText(DayPhase phase)
        {
            switch (phase)
            {
                case DayPhase.Open:
                    return UiStringKeys.Day1ChecklistPhaseOpen;
                case DayPhase.Night:
                    return UiStringKeys.Day1ChecklistPhaseNight;
                default:
                    return UiStringKeys.Day1ChecklistPhaseMorning;
            }
        }

        private void MarkFlagCompleted(string flagKey)
        {
            var progression = _progressionRepository.GetProgression();
            if (progression == null)
                return;

            if (SetFlagIfUnset(progression, flagKey))
            {
                _progressionRepository.SaveProgression(progression);
            }
        }

        private static bool SetFlagIfUnset(ShopProgressionState progression, string flagKey)
        {
            if (progression == null || string.IsNullOrWhiteSpace(flagKey) || progression.GetTutorialFlag(flagKey))
                return false;

            progression.SetTutorialFlag(flagKey, true);
            return true;
        }

        private static int CountCompletedFlags(ShopProgressionState progression)
        {
            if (progression == null)
                return 0;

            int count = 0;
            for (int i = 0; i < Day1TutorialFlagKeys.AllKeys.Length; i++)
            {
                if (progression.GetTutorialFlag(Day1TutorialFlagKeys.AllKeys[i]))
                {
                    count++;
                }
            }

            return count;
        }

        private int CountPositiveWalletTransactions(TransactionType type)
        {
            var wallet = _walletRepository?.GetWallet();
            if (wallet == null || wallet.History == null)
                return 0;

            int count = 0;
            for (int i = 0; i < wallet.History.Count; i++)
            {
                var tx = wallet.History[i];
                if (tx != null && tx.Type == type && tx.Amount > 0m)
                {
                    count++;
                }
            }

            return count;
        }

        private void SyncWalletBaselines()
        {
            _lastSeenRepairTxCount = CountPositiveWalletTransactions(TransactionType.RepairFee);
        }
    }
}