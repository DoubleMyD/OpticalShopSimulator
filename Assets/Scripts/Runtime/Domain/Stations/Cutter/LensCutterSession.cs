using System;
using OpticalShop.Domain.Common;

namespace OpticalShop.Domain.Stations.Cutter
{
    /// <summary>
    /// Lens Cutter Workbench session matching Master GDD §§7.2, 10, 17 (D5/D14/D19/D20), 20.4.
    /// Pure C# domain model driven via explicit Tick(float deltaTime, bool isBraking) and injected IRandomProvider.
    /// </summary>
    public class LensCutterSession : IStationSession, ISimulationTickable
    {
        public const float TIER1_CORE_CUT_SECONDS = 4.0f;
        public const float TIER2_CORE_CUT_SECONDS = 6.0f;
        public const float TIER3_CORE_CUT_SECONDS = 8.0f;

        public const float TIER2_STRESS_RATE_PER_SECOND = 15.0f;
        public const float TIER3_STRESS_RATE_PER_SECOND = 20.0f;
        public const float BRAKE_STRESS_DECAY_PER_SECOND = 10.0f;
        public const float BRAKE_PROGRESS_MULTIPLIER = 0.50f;
        public const float WORN_CRITICAL_PROGRESS_MULTIPLIER = 0.60f;

        public const float HAZARD_STRESS_THRESHOLD = 75.0f;
        public const float IMMEDIATE_SHATTER_STRESS = 100.0f;
        public const int HAZARD_SHATTER_CHANCE_PERCENT = 75;

        public const float STANDARD_LOAD_UNLOAD_SECONDS = 5.0f;
        public const float AUTO_FEED_CLAMP_LOAD_UNLOAD_SECONDS = 1.0f;

        private readonly IRandomProvider _randomProvider;

        public bool IsActive { get; private set; }
        public TestinaHead ActiveHead { get; private set; }

        public string InsertedFrameId { get; private set; }
        public string InsertedLensId { get; private set; }
        public string ReservedLensId { get; private set; }
        public int MaterialTier { get; private set; }

        public bool HasAutoFeedClamp { get; private set; }
        public float LoadUnloadDurationSeconds => HasAutoFeedClamp
            ? AUTO_FEED_CLAMP_LOAD_UNLOAD_SECONDS
            : STANDARD_LOAD_UNLOAD_SECONDS;

        public float CutProgress { get; private set; } // 0.0 to 1.0
        public bool IsCutting { get; private set; }
        public bool IsShattered { get; private set; }
        public bool IsCutComplete => CutProgress >= 1.0f && !IsShattered;

        public bool HasStressBar => MaterialTier >= 2;
        public float CuttingStress { get; private set; } // 0 to 100
        public float PeakCuttingStress { get; private set; }
        public bool StressExceededHazardThreshold { get; private set; }
        public bool StartedWithExhaustedHead { get; private set; }
        public bool StartedWithUnderTieredHead { get; private set; }

        public bool HasAnyHazard =>
            StressExceededHazardThreshold ||
            StartedWithExhaustedHead ||
            StartedWithUnderTieredHead;

        public int RequiredHeadTier => Math.Max(1, MaterialTier);
        public bool IsUnderTieredWarning => ActiveHead == null || !ActiveHead.IsCompatibleWithTier(MaterialTier);

        public int ShatterCount { get; private set; }
        public bool RequiresSpareLensRetry => IsShattered && !string.IsNullOrEmpty(InsertedFrameId);
        public bool IsCancelledToStock { get; private set; }

        /// <summary>Critical wear (&lt; 20%) reduces cut progress speed by 40% (×0.60) while leaving stress rate unchanged.</summary>
        public float SpeedMultiplier => ActiveHead != null && ActiveHead.IsWornCritical
            ? WORN_CRITICAL_PROGRESS_MULTIPLIER
            : 1.0f;

        public float NominalCutDuration => MaterialTier switch
        {
            <= 1 => TIER1_CORE_CUT_SECONDS,
            2 => TIER2_CORE_CUT_SECONDS,
            _ => TIER3_CORE_CUT_SECONDS
        };

        public float BaseStressRatePerSecond => MaterialTier switch
        {
            <= 1 => 0f,
            2 => TIER2_STRESS_RATE_PER_SECOND,
            _ => TIER3_STRESS_RATE_PER_SECOND
        };

        public LensCutterSession(
            TestinaHead initialHead = null,
            IRandomProvider randomProvider = null,
            bool hasAutoFeedClamp = false)
        {
            ActiveHead = initialHead ?? new TestinaHead(TestinaType.Steel);
            _randomProvider = randomProvider ?? new DefaultRandomProvider();
            HasAutoFeedClamp = hasAutoFeedClamp;
            IsActive = false;
        }

        public void SetAutoFeedClamp(bool enabled)
        {
            HasAutoFeedClamp = enabled;
        }

        public void EquipHead(TestinaHead newHead)
        {
            if (IsCutting) return;
            ActiveHead = newHead ?? throw new ArgumentNullException(nameof(newHead));
        }

        public Result LoadMaterials(string frameId, string lensId, int materialTier)
        {
            if (IsCutting) return Result.Failure("Cannot load materials while machine is cutting.");
            if (string.IsNullOrEmpty(frameId) || string.IsNullOrEmpty(lensId))
                return Result.Failure("Both frame and lens must be supplied.");

            InsertedFrameId = frameId;
            InsertedLensId = lensId;
            ReservedLensId = lensId;
            MaterialTier = Math.Max(1, materialTier);
            CutProgress = 0f;
            CuttingStress = 0f;
            PeakCuttingStress = 0f;
            StressExceededHazardThreshold = false;
            StartedWithExhaustedHead = false;
            StartedWithUnderTieredHead = false;
            IsShattered = false;
            IsCancelledToStock = false;
            ShatterCount = 0;
            IsActive = true;

            return Result.Success();
        }

        public Result LoadMaterials(string frameId, int frameTier, string lensId, int lensTier)
        {
            int effectiveTier = Math.Max(1, Math.Max(frameTier, lensTier));
            return LoadMaterials(frameId, lensId, effectiveTier);
        }

        public Result StartCut()
        {
            if (!IsActive || string.IsNullOrEmpty(InsertedFrameId) || string.IsNullOrEmpty(InsertedLensId))
                return Result.Failure("Materials not loaded.");

            if (ActiveHead == null)
                return Result.Failure("No testina head equipped on spindle.");

            if (IsCutting)
                return Result.Failure("Cut already in progress.");

            StartedWithExhaustedHead = ActiveHead.IsExhausted;
            StartedWithUnderTieredHead = !ActiveHead.IsCompatibleWithTier(MaterialTier);
            CutProgress = 0f;
            CuttingStress = 0f;
            PeakCuttingStress = 0f;
            StressExceededHazardThreshold = false;
            IsShattered = false;
            IsCancelledToStock = false;
            IsCutting = true;

            return Result.Success();
        }

        public void Tick(float deltaTime)
        {
            Tick(deltaTime, isBraking: false);
        }

        public void TickCut(float deltaTime)
        {
            Tick(deltaTime, isBraking: false);
        }

        public void Tick(float deltaTime, bool isBraking)
        {
            if (!IsCutting || IsCutComplete || IsShattered || deltaTime <= 0f)
                return;

            float nominalDuration = NominalCutDuration;
            bool effectiveBrake = isBraking && HasStressBar;
            float progressSpeedMult = SpeedMultiplier * (effectiveBrake ? BRAKE_PROGRESS_MULTIPLIER : 1.0f);
            float dtToComplete = Math.Max(0f, (1.0f - CutProgress) * nominalDuration / progressSpeedMult);

            if (HasStressBar && !effectiveBrake && BaseStressRatePerSecond > 0f)
            {
                float dtToShatter = Math.Max(0f, (IMMEDIATE_SHATTER_STRESS - CuttingStress) / BaseStressRatePerSecond);
                if (dtToShatter <= deltaTime + 1e-6f && dtToShatter < dtToComplete)
                {
                    CutProgress = Math.Min(0.9999f, CutProgress + (dtToShatter * progressSpeedMult / nominalDuration));
                    CuttingStress = IMMEDIATE_SHATTER_STRESS;
                    PeakCuttingStress = IMMEDIATE_SHATTER_STRESS;
                    StressExceededHazardThreshold = true;
                    TriggerShatter();
                    return;
                }
            }

            float appliedDt = Math.Min(deltaTime, dtToComplete);

            if (HasStressBar)
            {
                float stressDelta = effectiveBrake
                    ? (-BRAKE_STRESS_DECAY_PER_SECOND * appliedDt)
                    : (BaseStressRatePerSecond * appliedDt);

                CuttingStress = Math.Max(0f, Math.Min(IMMEDIATE_SHATTER_STRESS, CuttingStress + stressDelta));
                if (CuttingStress > PeakCuttingStress)
                    PeakCuttingStress = CuttingStress;
                if (CuttingStress > HAZARD_STRESS_THRESHOLD)
                    StressExceededHazardThreshold = true;
            }

            CutProgress += (appliedDt * progressSpeedMult) / nominalDuration;

            if (CuttingStress >= IMMEDIATE_SHATTER_STRESS - 1e-4f && CutProgress < 1.0f - 1e-5f)
            {
                TriggerShatter();
                return;
            }

            if (CutProgress >= 1.0f - 1e-5f)
            {
                CutProgress = 1.0f;
                IsCutting = false;

                // Every cutting attempt consumes 1 use (clamped at 0) per GDD §7.2
                ActiveHead?.ConsumeCut();

                if (HasAnyHazard)
                {
                    int roll = _randomProvider.Next(0, 100);
                    if (roll < HAZARD_SHATTER_CHANCE_PERCENT)
                    {
                        IsShattered = true;
                        InsertedLensId = null;
                        ShatterCount++;
                    }
                }
            }
        }

        private void TriggerShatter()
        {
            ActiveHead?.ConsumeCut();
            IsShattered = true;
            IsCutting = false;
            InsertedLensId = null; // Raw lens is destroyed; frame remains on tray
            ShatterCount++;
        }

        public Result RetryWithSpareLens(string spareLensId = null)
        {
            if (!IsShattered || string.IsNullOrEmpty(InsertedFrameId))
                return Result.Failure("No shattered lens job awaiting retry.");

            string lensToLoad = !string.IsNullOrEmpty(spareLensId) ? spareLensId : ReservedLensId;
            if (string.IsNullOrEmpty(lensToLoad))
                return Result.Failure("Spare lens SKU must be provided.");

            InsertedLensId = lensToLoad;
            ReservedLensId = lensToLoad;
            CutProgress = 0f;
            CuttingStress = 0f;
            PeakCuttingStress = 0f;
            StressExceededHazardThreshold = false;
            StartedWithExhaustedHead = false;
            StartedWithUnderTieredHead = false;
            IsShattered = false;
            IsCutting = false;
            IsCancelledToStock = false;
            IsActive = true;

            return Result.Success();
        }

        /// <summary>
        /// Cancels the order when no spare lens is available (Decision D19):
        /// returns the undamaged frame ID to stock and marks session inactive.
        /// </summary>
        public Result CancelOrderNoSpareLens(out string returnedFrameId)
        {
            returnedFrameId = InsertedFrameId;
            if (string.IsNullOrEmpty(returnedFrameId) && !IsShattered)
                return Result.Failure("No active or shattered job to cancel.");

            IsCutting = false;
            IsActive = false;
            IsCancelledToStock = true;
            InsertedFrameId = null;
            InsertedLensId = null;
            CutProgress = 0f;
            CuttingStress = 0f;
            return Result.Success();
        }

        public Result ClearSlotsOnSave()
        {
            // Safety rule (GDD Section 12): active items clear back to storage on save
            if (IsCutting) IsCutting = false;
            InsertedFrameId = null;
            InsertedLensId = null;
            ReservedLensId = null;
            CutProgress = 0f;
            CuttingStress = 0f;
            IsActive = false;
            return Result.Success();
        }

        public Result TerminateSession()
        {
            IsCutting = false;
            IsActive = false;
            return Result.Success();
        }
    }
}
