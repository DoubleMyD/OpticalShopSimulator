using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace Blocks.Gameplay.Customers
{
    /// <summary>
    /// Wrapper for NavMeshAgent to simplify pathfinding logic for the Customer FSM.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class CustomerNavigator : MonoBehaviour, ICustomerNavigator
    {
        private NavMeshAgent agent;
        private Coroutine moveCoroutine;
        private Coroutine smoothMoveCoroutine;
        private bool isAligningRotation = false; // Tracks if we are currently performing the final rotation

        public bool IsWalking => agent.velocity.sqrMagnitude > 0.01f;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
        }

        /// <summary>
        /// Commands the customer to move to a specific position.
        /// </summary>
        public void MoveTo(Vector3 destination)
        {
            CancelAlignment();

            if (!agent.enabled)
            {
                agent.enabled = true;
            }

            if (agent.isOnNavMesh)
            {
                agent.isStopped = false;
                agent.SetDestination(destination);
            }
            else
            {
                Debug.LogWarning($"[CustomerNavigator] {gameObject.name} is not on a NavMesh. Ensure the scene has a baked NavMesh.");
            }
        }

        /// <summary>
        /// Commands the customer to move to a specific position and face a specific rotation upon arrival.
        /// </summary>
        public void MoveTo(Vector3 destination, Quaternion finalRotation)
        {
            MoveTo(destination); // Start the positional movement

            // Kick off the routine to handle the rotation once we arrive

            moveCoroutine = StartCoroutine(MoveAndAlignRoutine(finalRotation));
        }

        /// <summary>
        /// Immediately stops the customer's movement.
        /// </summary>
        public void Stop()
        {
            CancelAlignment();
            if (agent.isOnNavMesh && agent.enabled)
            {
                agent.isStopped = true;
            }
        }

        /// <summary>
        /// Resets the agent path and stops movement completely.
        /// </summary>
        public void ResetPath()
        {
            CancelAlignment();
            if (agent.isOnNavMesh && agent.enabled)
            {
                agent.ResetPath();
                agent.isStopped = true;
            }
        }

        /// <summary>
        /// Enables or disables the NavMeshAgent component.
        /// Useful when snapping characters to chairs or pooling.
        /// </summary>
        public void SetEnabled(bool isEnabled)
        {
            if (agent != null)
            {
                agent.enabled = isEnabled;
            }
        }

        /// <summary>
        /// Checks if the customer has arrived at their requested destination and finished any requested rotations.
        /// </summary>
        public bool HasReachedDestination()
        {
            // If we are currently spinning to face our final rotation, we haven't "arrived" yet!
            if (isAligningRotation) return false;

            return CheckPositionReached();
        }

        /// <summary>
        /// Internal check to see if the NavMeshAgent has physically reached its target Vector3.
        /// </summary>
        private bool CheckPositionReached()
        {
            if (!agent.isOnNavMesh || !agent.enabled) return false;

            if (!agent.pathPending)
            {
                if (agent.remainingDistance <= agent.stoppingDistance)
                {
                    if (!agent.hasPath || agent.velocity.sqrMagnitude == 0f)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        /// <summary>
        /// Adjusts movement speed dynamically.
        /// </summary>
        public void SetSpeed(float speed)
        {
            if (agent != null)
            {
                agent.speed = speed;
            }
        }

        public void WarpTo(Vector3 position, Quaternion lookRotation)
        {
            CancelAlignment();
            if (!agent.enabled)
            {
                agent.enabled = true;
            }
            transform.SetPositionAndRotation(position, lookRotation);
            agent.Warp(position);
            agent.ResetPath();
        }

        /// <summary>
        /// Disables the agent and smoothly transitions the customer to the target transform, invoking a callback when complete.
        /// </summary>
        public Coroutine SmoothMoveToTarget(Transform targetTransform, float duration, Action onCompleted = null)
        {
            CancelAlignment();
            smoothMoveCoroutine = StartCoroutine(SmoothMoveAndRotateRoutine(targetTransform, duration, onCompleted));
            return smoothMoveCoroutine;
        }

        /// <summary>
        /// Smoothly lerps the customer from their current position to a target transform (like a chair).
        /// </summary>
        private IEnumerator SmoothMoveAndRotateRoutine(Transform targetTransform, float duration, Action onCompleted = null)
        {
            SetEnabled(false); // Disable agent so it stops fighting manual movement

            Vector3 startPos = transform.position;
            Quaternion startRot = transform.rotation;


            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                // Optional: apply ease-in-out curve for smoother motion

                float smoothT = Mathf.SmoothStep(0f, 1f, t);

                transform.SetPositionAndRotation(
                    Vector3.Lerp(startPos, targetTransform.position, smoothT),
                    Quaternion.Slerp(startRot, targetTransform.rotation, smoothT)
                );

                yield return null;
            }

            // Ensure exact final placement
            transform.SetPositionAndRotation(targetTransform.position, targetTransform.rotation);
            onCompleted?.Invoke();
        }

        /// <summary>
        /// Waits for the agent to reach its destination, then smoothly rotates it to the target rotation.
        /// </summary>
        private IEnumerator MoveAndAlignRoutine(Quaternion finalRotation)
        {
            isAligningRotation = true; // Lock HasReachedDestination to false

            // 1. Wait until the NavMeshAgent physically reaches the target position
            while (!CheckPositionReached())
            {
                yield return null;
            }

            // 2. Disable agent rotation so it doesn't fight our manual rotation
            agent.updateRotation = false;

            // 3. Smoothly spin to face the target rotation over 0.25 seconds
            float elapsed = 0f;
            float duration = 0.25f;

            Quaternion startRot = transform.rotation;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                transform.rotation = Quaternion.Slerp(startRot, finalRotation, t);
                yield return null;
            }

            // 4. Snap to perfect final rotation, restore agent settings, and unlock HasReachedDestination
            transform.rotation = finalRotation;
            agent.updateRotation = true;
            isAligningRotation = false;

        }

        /// <summary>
        /// Safely halts the alignment coroutine and cleans up state if a new command is issued mid-turn.
        /// </summary>
        private void CancelAlignment()
        {
            if (moveCoroutine != null)
            {
                StopCoroutine(moveCoroutine);
                moveCoroutine = null;
            }
            if (smoothMoveCoroutine != null)
            {
                StopCoroutine(smoothMoveCoroutine);
                smoothMoveCoroutine = null;
            }
            isAligningRotation = false;

            // Ensure the agent is allowed to rotate itself again if we cancelled mid-spin

            if (agent != null) agent.updateRotation = true;

        }
    }
}
