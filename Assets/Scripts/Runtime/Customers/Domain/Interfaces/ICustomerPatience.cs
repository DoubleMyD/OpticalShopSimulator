using System;
using UnityEngine.Events;

namespace Blocks.Gameplay.Customers
{
    /// <summary>
    /// Port interface abstracting customer patience tracking according to Master GDD §§6 &amp; 8.
    /// </summary>
    public interface ICustomerPatience
    {
        float CurrentPatience { get; }
        float MaxPatience { get; }
        bool IsDepleted { get; }
        bool IsPaused { get; }
        float EffectiveDecayRate { get; }

        event Action<CustomerPatience.PatienceData> OnPatienceChanged;
        UnityEvent OnPatienceDepleted { get; }

        void PauseDecay();
        void ResumeDecay();
        void StartDecay();
        void SetPosture(bool isSeated);
        void SetGraffitiPenalty(bool hasGraffiti);
        void SetBlockedLanesPenalty(bool hasBlockedLanes);
        void SetFrozen(bool isFrozen);
        void SetClosingAccelerated(bool isAccelerated);
        void SetBouncerMultiplier(float multiplier);
        void SetDecayMultiplier(float multiplier);
        void SyncFromDomain();
        void ResetPatience(float? targetValue = null);
        void ModifyPatience(float amount);
        void SetMaxPatience(float newMaxPatience);
        void SetDecayRate(float newDecayRate);
    }
}
