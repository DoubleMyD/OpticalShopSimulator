using System;
using OpticalShop.Domain.Common;

namespace OpticalShop.Domain.Stations.Cutter
{
    public class LensCutterSession : IStationSession, ISimulationTickable
    {
        private readonly IRandomProvider _randomProvider;

        public bool IsActive { get; private set; }
        public TestinaHead ActiveHead { get; private set; }

        public string InsertedFrameId { get; private set; }
        public string InsertedLensId { get; private set; }
        public int MaterialTier { get; private set; }

        public float CutProgress { get; private set; } // 0.0 to 1.0
        public bool IsCutting { get; private set; }
        public bool IsShattered { get; private set; }
        public bool IsCutComplete => CutProgress >= 1.0f;

        public float SpeedMultiplier => ActiveHead != null && ActiveHead.IsWornCritical ? 0.60f : 1.0f; // -40% speed if worn <20%

        public LensCutterSession(TestinaHead initialHead = null, IRandomProvider randomProvider = null)
        {
            ActiveHead = initialHead ?? new TestinaHead(TestinaType.Steel);
            _randomProvider = randomProvider ?? new DefaultRandomProvider();
            IsActive = false;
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
            MaterialTier = materialTier;
            CutProgress = 0f;
            IsShattered = false;
            IsActive = true;

            return Result.Success();
        }

        public Result StartCut()
        {
            if (!IsActive || string.IsNullOrEmpty(InsertedFrameId) || string.IsNullOrEmpty(InsertedLensId))
                return Result.Failure("Materials not loaded.");

            if (ActiveHead == null)
                return Result.Failure("No testina head equipped on spindle.");

            // Calculate Shatter Risk (GDD Section 7.2)
            // 75% shatter risk if head is exhausted (0 cuts) or under-tiered
            bool underTiered = !ActiveHead.IsCompatibleWithTier(MaterialTier);
            bool exhausted = ActiveHead.IsExhausted;

            if (underTiered || exhausted)
            {
                int roll = _randomProvider.Next(0, 100);
                if (roll < 75)
                {
                    // Shatter Event!
                    IsShattered = true;
                    IsCutting = false;
                    InsertedLensId = null; // Raw lens is destroyed
                    return Result.Failure("Shatter! Lens shattered due to critical wear or material mismatch.");
                }
            }

            IsCutting = true;
            return Result.Success();
        }

        public void Tick(float deltaTime)
        {
            TickCut(deltaTime);
        }

        public void TickCut(float deltaTime, float baseCutDuration = 5.0f)
        {
            if (!IsCutting || IsCutComplete || IsShattered) return;

            float effectiveDuration = baseCutDuration / SpeedMultiplier;
            CutProgress += deltaTime / effectiveDuration;

            if (CutProgress >= 1.0f)
            {
                CutProgress = 1.0f;
                IsCutting = false;
                ActiveHead.ConsumeCut(); // Service life consumed by 1 cut
            }
        }

        public Result ClearSlotsOnSave()
        {
            // Safety rule (GDD Section 12): active items clear back to storage on save
            if (IsCutting) IsCutting = false;
            InsertedFrameId = null;
            InsertedLensId = null;
            CutProgress = 0f;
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
