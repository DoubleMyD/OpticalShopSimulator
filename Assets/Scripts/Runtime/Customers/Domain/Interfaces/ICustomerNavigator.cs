using System;
using UnityEngine;

namespace Blocks.Gameplay.Customers
{
    /// <summary>
    /// Port interface abstracting locomotion and physical orientation for customers.
    /// </summary>
    public interface ICustomerNavigator
    {
        bool IsWalking { get; }
        void MoveTo(Vector3 destination);
        void MoveTo(Vector3 destination, Quaternion finalRotation);
        Coroutine SmoothMoveToTarget(Transform targetTransform, float duration, Action onComplete = null);
        void Stop();
        void ResetPath();
        void SetEnabled(bool isEnabled);
        bool HasReachedDestination();
        void WarpTo(Vector3 position, Quaternion rotation);
    }
}
