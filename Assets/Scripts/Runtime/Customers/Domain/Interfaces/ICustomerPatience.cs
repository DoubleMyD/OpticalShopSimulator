using System;
using UnityEngine.Events;

namespace Blocks.Gameplay.Customers
{
    /// <summary>
    /// Port interface abstracting customer patience tracking according to GDD Section 6.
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
        void SetBouncerMultiplier(float multiplier);
        void SetDecayMultiplier(float multiplier);
        void SetClosingAccelerated(bool isAccelerated);
        void ResetPatience(float? targetValue = null);
        void ModifyPatience(float amount);
        void SetMaxPatience(float newMaxPatience);
        void SetDecayRate(float newDecayRate);
    }
}

