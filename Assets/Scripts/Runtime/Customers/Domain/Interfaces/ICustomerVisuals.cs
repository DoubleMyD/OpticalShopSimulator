using Blocks.Gameplay.Customers.Animations;
using UnityEngine;

namespace Blocks.Gameplay.Customers
{
    /// <summary>
    /// Port interface abstracting animation, gestures, poses, and clothing/palette visuals.
    /// </summary>
    public interface ICustomerVisuals
    {
        void Initialize(RuntimeAnimatorController controller);
        void RandomizePalette();
        void SetPose(StationPose pose);
        void SetWalking(bool isWalking);
        void SetSitting(bool isSitting);
        void PlayHappyReaction();
        void PlayAngryReaction();
        void StartIdleShuffle();
        void StopIdleShuffle();
    }
}

