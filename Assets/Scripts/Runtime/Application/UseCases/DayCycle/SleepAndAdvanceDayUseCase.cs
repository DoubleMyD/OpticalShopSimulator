using System;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UseCases.Persistence;
using OpticalShop.Application.UseCases.Rival;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Persistence;
using OpticalShop.Domain.Rival;

namespace OpticalShop.Application.UseCases.DayCycle
{
    public sealed class SleepAndAdvanceDayRequest
    {
        public string SlotKey { get; set; } = "save_slot_01";
        public decimal? CoreServiceRevenueOverride { get; set; }
        public int? SnapshottedRepLevelOverride { get; set; }
        public int? ActualOpticalCountOverride { get; set; }
        public int? ActualRepairCountOverride { get; set; }
        public bool EnableIncomingRivalAttacks { get; set; } = true;
    }

    public sealed class SleepAndAdvanceDayResult
    {
        public int CompletedDay { get; }
        public int NewDay { get; }
        public DayPhase NewPhase { get; }
        public WorkbenchSafetyResetResult SafetyEjectionResult { get; }
        public WorkbenchSafetyResetResult BedtimeSweepResult { get; }
        public DailyRivalResolutionResult RivalResolution { get; }
        public MorningTransitionResult MorningInventoryResult { get; }
        public MorningAttackTurnResult MorningAttackResult { get; }
        public SaveSlotMetadata SaveMetadata { get; }
        public decimal DailyTargetRevenue { get; }
        public decimal DailyCoreServiceRevenue { get; }

        public SleepAndAdvanceDayResult(
            int completedDay,
            int newDay,
            DayPhase newPhase,
            WorkbenchSafetyResetResult safetyEjectionResult,
            WorkbenchSafetyResetResult bedtimeSweepResult,
            DailyRivalResolutionResult rivalResolution,
            MorningTransitionResult morningInventoryResult,
            MorningAttackTurnResult morningAttackResult,
            SaveSlotMetadata saveMetadata,
            decimal dailyTargetRevenue,
            decimal dailyCoreServiceRevenue)
        {
            CompletedDay = completedDay;
            NewDay = newDay;
            NewPhase = newPhase;
            SafetyEjectionResult = safetyEjectionResult;
            BedtimeSweepResult = bedtimeSweepResult;
            RivalResolution = rivalResolution;
            MorningInventoryResult = morningInventoryResult;
            MorningAttackResult = morningAttackResult;
            SaveMetadata = saveMetadata;
            DailyTargetRevenue = dailyTargetRevenue;
            DailyCoreServiceRevenue = dailyCoreServiceRevenue;
        }
    }

    /// <summary>
    /// Orchestrates the complete Office Bed Night -> Morning sequence in strict Master GDD order:
    /// 1) Workbench safety ejection &amp; bedtime floor-box sweep to Backroom (GDD §12)
    /// 2) Overnight rival resolution (CoreServiceRevenue vs R_target, -5%/+5%/Bankrupt, transient D26 reset, financial report) (GDD §§9, 11, D15)
    /// 3) Advance Day -> Morning, promote InTransit -> Boxed + D17 ImpulseRack auto-refill, and roll Morning incoming rival attack (GDD §§2, 4, 8, D17)
    /// 4) Atomic save (.tmp + File.Replace + .bak) capturing Day N+1 Morning state without re-sweeping newly delivered Morning boxes (GDD §§12, 20.10)
    /// Pure C# application service.
    /// </summary>
    public class SleepAndAdvanceDayUseCase
    {
        private readonly IDayCycleRepository _dayCycleRepository;
        private readonly IWalletRepository _walletRepository;
        private readonly IReputationRepository _reputationRepository;
        private readonly IRivalShopRepository _rivalRepository;
        private readonly IShopProgressionRepository _progressionRepository;
        private readonly IWorkbenchSafetyService _workbenchSafetyService;
        private readonly IInventoryService _inventoryService;
        private readonly ProcessOvernightRivalTurnUseCase _overnightRivalTurnUseCase;
        private readonly AdvanceDayUseCase _advanceDayUseCase;
        private readonly SaveGameUseCase _saveGameUseCase;
        private readonly ICatalogProvider _catalogProvider;
        private readonly IAudioPort _audioPort;
        private readonly Func<(int optical, int repair)?> _activeRosterCountsProvider;

        private int _dayStartWalletTxIndex;
        private int _dayStartXp;

        public SleepAndAdvanceDayUseCase(
            IDayCycleRepository dayCycleRepository,
            IWalletRepository walletRepository,
            IReputationRepository reputationRepository,
            IRivalShopRepository rivalRepository,
            IShopProgressionRepository progressionRepository,
            IWorkbenchSafetyService workbenchSafetyService,
            IInventoryService inventoryService,
            ProcessOvernightRivalTurnUseCase overnightRivalTurnUseCase,
            AdvanceDayUseCase advanceDayUseCase,
            SaveGameUseCase saveGameUseCase,
            ICatalogProvider catalogProvider = null,
            IAudioPort audioPort = null,
            Func<(int optical, int repair)?> activeRosterCountsProvider = null)
        {
            _dayCycleRepository = dayCycleRepository ?? throw new ArgumentNullException(nameof(dayCycleRepository));
            _walletRepository = walletRepository ?? throw new ArgumentNullException(nameof(walletRepository));
            _reputationRepository = reputationRepository ?? throw new ArgumentNullException(nameof(reputationRepository));
            _rivalRepository = rivalRepository ?? throw new ArgumentNullException(nameof(rivalRepository));
            _progressionRepository = progressionRepository;
            _workbenchSafetyService = workbenchSafetyService;
            _inventoryService = inventoryService;
            _overnightRivalTurnUseCase = overnightRivalTurnUseCase ?? throw new ArgumentNullException(nameof(overnightRivalTurnUseCase));
            _advanceDayUseCase = advanceDayUseCase ?? throw new ArgumentNullException(nameof(advanceDayUseCase));
            _saveGameUseCase = saveGameUseCase ?? throw new ArgumentNullException(nameof(saveGameUseCase));
            _catalogProvider = catalogProvider;
            _audioPort = audioPort;
            _activeRosterCountsProvider = activeRosterCountsProvider;
        }

        public void ResetDayBaselines(int walletTransactionCount, int currentXp)
        {
            _dayStartWalletTxIndex = Math.Max(0, walletTransactionCount);
            _dayStartXp = Math.Max(0, currentXp);
        }

        public Result<SleepAndAdvanceDayResult> Execute(
            string slotKey = "save_slot_01",
            bool enableIncomingRivalAttacks = true)
        {
            return Execute(new SleepAndAdvanceDayRequest
            {
                SlotKey = slotKey,
                EnableIncomingRivalAttacks = enableIncomingRivalAttacks
            });
        }

        public Result<SleepAndAdvanceDayResult> Execute(SleepAndAdvanceDayRequest request)
        {
            if (request == null)
                return Result.Failure<SleepAndAdvanceDayResult>("Sleep request cannot be null.");

            string slotKey = string.IsNullOrWhiteSpace(request.SlotKey) ? "save_slot_01" : request.SlotKey;

            var dayCycle = _dayCycleRepository.GetDayCycle();
            if (dayCycle == null)
                return Result.Failure<SleepAndAdvanceDayResult>("Day cycle instance not found.");

            if (dayCycle.IsPaused)
                return Result.Failure<SleepAndAdvanceDayResult>("Cannot sleep while the game is paused.");

            if (!dayCycle.IsNight)
                return Result.Failure<SleepAndAdvanceDayResult>($"Cannot sleep during '{dayCycle.CurrentPhase}' phase. Must be in Night phase.");

            var wallet = _walletRepository.GetWallet();
            var reputation = _reputationRepository.GetReputationEngine();
            var rival = _rivalRepository.GetRivalShop();
            if (wallet == null || reputation == null || rival == null)
                return Result.Failure<SleepAndAdvanceDayResult>("Required economy or rival aggregates are missing.");

            int completedDay = dayCycle.CurrentDay;

            // Step 1: Workbench Safety Ejection & Bedtime Floor-Box Sweep (ending Day N)
            WorkbenchSafetyResetResult safetyEjectResult = null;
            WorkbenchSafetyResetResult bedtimeSweepResult = null;
            int totalClearedLenses = 0;
            int totalClearedFrames = 0;
            int totalSweptBoxes = 0;
            int totalSweptUnits = 0;

            if (_workbenchSafetyService != null)
            {
                safetyEjectResult = _workbenchSafetyService.EjectActiveSlotsToShelves();
                if (safetyEjectResult != null)
                {
                    totalClearedLenses += safetyEjectResult.ClearedLenses;
                    totalClearedFrames += safetyEjectResult.ClearedFrames;
                }

                bedtimeSweepResult = _workbenchSafetyService.SweepBedtimeFloorBoxes();
                if (bedtimeSweepResult != null)
                {
                    totalSweptBoxes += bedtimeSweepResult.SweptBoxCount;
                    totalSweptUnits += bedtimeSweepResult.SweptBoxUnits;
                }
            }
            else if (_inventoryService != null)
            {
                int released = _inventoryService.ReleaseAllReservedOrdersToStorage(out int extraFrames, out int extraLenses);
                if (released > 0)
                {
                    totalClearedFrames += extraFrames;
                    totalClearedLenses += extraLenses;
                }
                safetyEjectResult = new WorkbenchSafetyResetResult(totalClearedLenses, totalClearedFrames);

                var boxSweep = _inventoryService.SweepBoxedToBackroom();
                if (boxSweep != null)
                {
                    totalSweptBoxes += boxSweep.SweptBoxCount;
                    totalSweptUnits += boxSweep.SweptUnitCount;
                }
                bedtimeSweepResult = new WorkbenchSafetyResetResult(0, 0, totalSweptBoxes, totalSweptUnits);
            }

            var preCapturedSafetyResult = new WorkbenchSafetyResetResult(
                totalClearedLenses,
                totalClearedFrames,
                totalSweptBoxes,
                totalSweptUnits);

            // Step 2: Overnight Rival Resolution + End-of-Day Financial Report (ending Day N, D15)
            int txStart = _dayStartWalletTxIndex <= wallet.History.Count ? _dayStartWalletTxIndex : 0;
            decimal coreServiceRevenue = 0m;
            decimal ancillaryRevenue = 0m;
            decimal stockExpenses = 0m;
            decimal upgradeExpenses = 0m;
            decimal sabotageExpenses = 0m;
            int completedSalesCount = 0;
            int completedRepairsCount = 0;

            for (int i = txStart; i < wallet.History.Count; i++)
            {
                var tx = wallet.History[i];
                if (tx == null)
                    continue;

                if (tx.Amount > 0m)
                {
                    if (EconomicBalanceModel.IsCoreServiceTransaction(tx.Type))
                        coreServiceRevenue += tx.Amount;
                    else
                        ancillaryRevenue += tx.Amount;

                    if (tx.Type == TransactionType.SaleFrame)
                        completedSalesCount++;
                    else if (tx.Type == TransactionType.RepairFee)
                        completedRepairsCount++;
                }
                else if (tx.Type == TransactionType.StockProcurement
                         || tx.Type == TransactionType.EmergencyCreditProcurement
                         || tx.Type == TransactionType.TestinaReplacement)
                {
                    stockExpenses += Math.Abs(tx.Amount);
                }
                else if (tx.Type == TransactionType.MachineUpgrade
                         || tx.Type == TransactionType.FurniturePurchase
                         || tx.Type == TransactionType.CommercialBuyoutDeed)
                {
                    upgradeExpenses += Math.Abs(tx.Amount);
                }
                else if (tx.Type == TransactionType.SabotageDeployment
                         || tx.Type == TransactionType.NightPatrolBribe)
                {
                    sabotageExpenses += Math.Abs(tx.Amount);
                }
            }

            if (request.CoreServiceRevenueOverride.HasValue)
            {
                coreServiceRevenue = Math.Max(0m, request.CoreServiceRevenueOverride.Value);
            }

            int snapshottedLevel = request.SnapshottedRepLevelOverride
                ?? (dayCycle.SnapshottedOpenRepLevel > 0 ? dayCycle.SnapshottedOpenRepLevel : reputation.CurrentLevel);

            int actualOptical;
            int actualRepair;
            if (request.ActualOpticalCountOverride.HasValue && request.ActualRepairCountOverride.HasValue)
            {
                actualOptical = Math.Max(0, request.ActualOpticalCountOverride.Value);
                actualRepair = Math.Max(0, request.ActualRepairCountOverride.Value);
            }
            else
            {
                var rosterCounts = _activeRosterCountsProvider?.Invoke();
                if (rosterCounts.HasValue)
                {
                    actualOptical = Math.Max(0, rosterCounts.Value.optical);
                    actualRepair = Math.Max(0, rosterCounts.Value.repair);
                }
                else
                {
                    (actualOptical, actualRepair) = EconomicBalanceModel.GetBaselineRosterCounts(snapshottedLevel);
                }
            }

            decimal dailyTarget = EconomicBalanceModel.CalculateTargetGrossRevenue(
                snapshottedLevel,
                actualOptical,
                actualRepair,
                _catalogProvider);

            var rivalResolutionResult = _overnightRivalTurnUseCase.ResolveEndOfDay(
                coreServiceRevenue,
                dailyTarget,
                resetDailyTransientFlags: true);

            if (rivalResolutionResult.IsFailure)
                return Result.Failure<SleepAndAdvanceDayResult>(rivalResolutionResult.Error);

            // Clear any lingering Day N Sidewalk Promoter before advancing to Day N+1 Morning
            var updatedRival = _rivalRepository.GetRivalShop();
            if (updatedRival != null && updatedRival.Attacks.HasSidewalkPromoter)
            {
                updatedRival.Attacks.DismissPromoter();
                _rivalRepository.SaveRivalShop(updatedRival);
            }

            var progression = _progressionRepository?.GetProgression();
            if (progression != null)
            {
                decimal netProfit = (coreServiceRevenue + ancillaryRevenue) - (stockExpenses + upgradeExpenses + sabotageExpenses);
                int xpEarned = reputation.CurrentXP - _dayStartXp;
                progression.AddFinancialReport(new DailyFinancialReportRecord(
                    completedDay,
                    coreServiceRevenue,
                    ancillaryRevenue,
                    dailyTarget,
                    stockExpenses,
                    upgradeExpenses,
                    sabotageExpenses,
                    netProfit,
                    completedSalesCount,
                    completedRepairsCount,
                    xpEarned,
                    wallet.Balance,
                    wallet.OutstandingCreditDebt));
                _progressionRepository.SaveProgression(progression);
            }

            // Step 3: Advance Day (Night -> Day N+1 Morning) + Morning Inventory Transition + Morning Rival Attack Check
            var advanceResult = _advanceDayUseCase.Execute();
            if (advanceResult.IsFailure)
                return Result.Failure<SleepAndAdvanceDayResult>(advanceResult.Error);

            MorningTransitionResult morningInventoryResult = _inventoryService?.ProcessMorningTransition();

            MorningAttackTurnResult morningAttackResult = null;
            if (request.EnableIncomingRivalAttacks)
            {
                var attackResult = _overnightRivalTurnUseCase.ProcessMorningTurn(dayCycle.CurrentDay);
                if (attackResult.IsFailure)
                    return Result.Failure<SleepAndAdvanceDayResult>(attackResult.Error);
                morningAttackResult = attackResult.Value;
            }

            // Step 4: Atomic Save (without re-sweeping Day N+1 Morning boxes)
            var saveResult = _saveGameUseCase.Execute(
                slotKey,
                runBedtimeSafetySweep: false,
                preCapturedSafetyResult: preCapturedSafetyResult);

            if (saveResult.IsFailure)
                return Result.Failure<SleepAndAdvanceDayResult>(saveResult.Error);

            _dayStartWalletTxIndex = wallet.History.Count;
            _dayStartXp = reputation.CurrentXP;

            _audioPort?.PlayCue(SoundCueId.SleepSnore);

            return Result.Success(new SleepAndAdvanceDayResult(
                completedDay,
                dayCycle.CurrentDay,
                dayCycle.CurrentPhase,
                safetyEjectResult,
                bedtimeSweepResult,
                rivalResolutionResult.Value,
                morningInventoryResult,
                morningAttackResult,
                saveResult.Value,
                dailyTarget,
                coreServiceRevenue));
        }
    }
}
