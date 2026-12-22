using System;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.DayCycle;

namespace OpticalShop.Application.UseCases.Rival
{
    public readonly struct GraffitiScrubTickResult
    {
        public bool IsScrubbing { get; }
        public int ActiveDecalIndex { get; }
        public float NormalizedProgress { get; }
        public bool CompletedDecal { get; }
        public int CompletedDecalIndex { get; }
        public int RemainingGraffitiCount { get; }
        public bool AllGraffitiCleaned { get; }

        public GraffitiScrubTickResult(
            bool isScrubbing,
            int activeDecalIndex,
            float normalizedProgress,
            bool completedDecal,
            int completedDecalIndex,
            int remainingGraffitiCount,
            bool allGraffitiCleaned)
        {
            IsScrubbing = isScrubbing;
            ActiveDecalIndex = activeDecalIndex;
            NormalizedProgress = normalizedProgress;
            CompletedDecal = completedDecal;
            CompletedDecalIndex = completedDecalIndex;
            RemainingGraffitiCount = remainingGraffitiCount;
            AllGraffitiCleaned = allGraffitiCleaned;
        }

        public static GraffitiScrubTickResult Idle(int remainingGraffitiCount) =>
            new GraffitiScrubTickResult(
                isScrubbing: false,
                activeDecalIndex: -1,
                normalizedProgress: 0f,
                completedDecal: false,
                completedDecalIndex: -1,
                remainingGraffitiCount: remainingGraffitiCount,
                allGraffitiCleaned: false);
    }

    /// <summary>
    /// Pure C# deterministic controller for scrubbing storefront graffiti decals ([Hold LMB] with Sponge).
    /// Calibrates per-decal duration so a 3-4 decal wave takes ~5.0 seconds total (GDD §§5, 8, 20.6).
    /// </summary>
    public sealed class GraffitiScrubSession
    {
        public const float TARGET_TOTAL_SCRUB_SECONDS = 5.0f;
        public const float MIN_PER_DECAL_SECONDS = 1.0f;
        public const float MAX_PER_DECAL_SECONDS = 2.0f;
        public const int DEFAULT_BATCH_DECAL_COUNT = 4;

        private readonly CleanGraffitiUseCase _cleanGraffitiUseCase;
        private readonly IRivalShopRepository _rivalRepository;
        private readonly IDayCycleRepository _dayCycleRepository;
        private readonly float _targetTotalScrubSeconds;

        private int _activeBatchDecalCount;
        private int _activeDecalIndex = -1;
        private float _elapsedSeconds;

        public int ActiveDecalIndex => _activeDecalIndex;
        public float ElapsedSeconds => _elapsedSeconds;
        public float CurrentDecalDurationSeconds => ComputeSecondsPerDecal(_activeBatchDecalCount, _targetTotalScrubSeconds);

        public float NormalizedProgress
        {
            get
            {
                if (_activeDecalIndex < 0)
                    return 0f;

                float duration = CurrentDecalDurationSeconds;
                if (duration <= 0f)
                    return 1f;

                return Clamp01(_elapsedSeconds / duration);
            }
        }

        public GraffitiScrubSession(
            CleanGraffitiUseCase cleanGraffitiUseCase,
            IRivalShopRepository rivalRepository,
            IDayCycleRepository dayCycleRepository,
            float targetTotalScrubSeconds = TARGET_TOTAL_SCRUB_SECONDS)
        {
            _cleanGraffitiUseCase = cleanGraffitiUseCase ?? throw new ArgumentNullException(nameof(cleanGraffitiUseCase));
            _rivalRepository = rivalRepository ?? throw new ArgumentNullException(nameof(rivalRepository));
            _dayCycleRepository = dayCycleRepository ?? throw new ArgumentNullException(nameof(dayCycleRepository));
            _targetTotalScrubSeconds = targetTotalScrubSeconds > 0f ? targetTotalScrubSeconds : TARGET_TOTAL_SCRUB_SECONDS;
        }

        public static bool IsCleaningPhaseAllowed(DayPhase phase) =>
            phase == DayPhase.Morning || phase == DayPhase.Open;

        public static float ComputeSecondsPerDecal(int batchDecalCount, float targetTotalSeconds = TARGET_TOTAL_SCRUB_SECONDS)
        {
            int count = batchDecalCount > 0 ? batchDecalCount : DEFAULT_BATCH_DECAL_COUNT;
            float raw = targetTotalSeconds / count;
            if (raw < MIN_PER_DECAL_SECONDS) return MIN_PER_DECAL_SECONDS;
            if (raw > MAX_PER_DECAL_SECONDS) return MAX_PER_DECAL_SECONDS;
            return raw;
        }

        public void SyncBatchFromCurrentState()
        {
            var rival = _rivalRepository.GetRivalShop();
            int currentCount = rival?.Attacks != null && rival.Attacks.HasGraffiti
                ? Math.Max(0, rival.Attacks.GraffitiCount)
                : 0;

            if (currentCount == 0)
            {
                Reset();
                return;
            }

            if (_activeBatchDecalCount <= 0 || currentCount > _activeBatchDecalCount)
            {
                _activeBatchDecalCount = currentCount;
            }
        }

        public void Reset()
        {
            _activeBatchDecalCount = 0;
            _activeDecalIndex = -1;
            _elapsedSeconds = 0f;
        }

        public void CancelActiveScrub()
        {
            _activeDecalIndex = -1;
            _elapsedSeconds = 0f;
        }

        public GraffitiScrubTickResult Tick(
            float deltaTime,
            int targetDecalIndex,
            bool isHoldingPrimaryMouse,
            bool isHoldingSponge,
            bool isPaused)
        {
            var rival = _rivalRepository.GetRivalShop();
            var dayCycle = _dayCycleRepository.GetDayCycle();

            int currentCount = rival?.Attacks != null && rival.Attacks.HasGraffiti
                ? Math.Max(0, rival.Attacks.GraffitiCount)
                : 0;

            if (currentCount == 0)
            {
                Reset();
                return GraffitiScrubTickResult.Idle(0);
            }

            SyncBatchFromCurrentState();

            DayPhase phase = dayCycle != null ? dayCycle.CurrentPhase : DayPhase.Morning;
            if (!IsCleaningPhaseAllowed(phase))
            {
                CancelActiveScrub();
                return GraffitiScrubTickResult.Idle(currentCount);
            }

            bool effectivePaused = isPaused || (dayCycle != null && dayCycle.IsPaused);
            if (effectivePaused)
            {
                return new GraffitiScrubTickResult(
                    isScrubbing: false,
                    activeDecalIndex: _activeDecalIndex,
                    normalizedProgress: NormalizedProgress,
                    completedDecal: false,
                    completedDecalIndex: -1,
                    remainingGraffitiCount: currentCount,
                    allGraffitiCleaned: false);
            }

            if (!isHoldingSponge || !isHoldingPrimaryMouse || targetDecalIndex < 0)
            {
                CancelActiveScrub();
                return GraffitiScrubTickResult.Idle(currentCount);
            }

            if (targetDecalIndex != _activeDecalIndex)
            {
                _activeDecalIndex = targetDecalIndex;
                _elapsedSeconds = 0f;
            }

            if (deltaTime > 0f)
            {
                _elapsedSeconds += deltaTime;
            }

            float requiredSeconds = CurrentDecalDurationSeconds;
            if (_elapsedSeconds + 0.0001f >= requiredSeconds)
            {
                int finishedIndex = _activeDecalIndex;
                CancelActiveScrub();

                var cleanResult = _cleanGraffitiUseCase.Execute(cleanAll: false);
                if (cleanResult.IsFailure)
                {
                    return GraffitiScrubTickResult.Idle(currentCount);
                }

                int remaining = cleanResult.Value;
                bool allCleaned = remaining == 0;
                if (allCleaned)
                {
                    _activeBatchDecalCount = 0;
                }

                return new GraffitiScrubTickResult(
                    isScrubbing: false,
                    activeDecalIndex: -1,
                    normalizedProgress: 1f,
                    completedDecal: true,
                    completedDecalIndex: finishedIndex,
                    remainingGraffitiCount: remaining,
                    allGraffitiCleaned: allCleaned);
            }

            return new GraffitiScrubTickResult(
                isScrubbing: true,
                activeDecalIndex: _activeDecalIndex,
                normalizedProgress: NormalizedProgress,
                completedDecal: false,
                completedDecalIndex: -1,
                remainingGraffitiCount: currentCount,
                allGraffitiCleaned: false);
        }

        private static float Clamp01(float value)
        {
            if (value < 0f) return 0f;
            if (value > 1f) return 1f;
            return value;
        }
    }
}
