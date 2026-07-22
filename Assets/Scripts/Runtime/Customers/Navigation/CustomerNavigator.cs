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
    public class CustomerNavigator : MonoBehaviour
    {
        private NavMeshAgent agent;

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
        /// Immediately stops the customer's movement.
        /// </summary>
        public void Stop()
        {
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
        /// Checks if the customer has arrived at their requested destination.
        /// </summary>
        public bool HasReachedDestination()
        {
            // Check if agent is on a NavMesh and actively calculating/following a path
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
            if (!agent.enabled)
            {
                agent.enabled = true;
            }
            transform.SetPositionAndRotation(position, lookRotation);
            agent.Warp(position);
            agent.ResetPath();
        }

        /// <summary>
        /// Smoothly lerps the customer from their current position to a target transform (like a chair).
        /// </summary>
        public IEnumerator SmoothMoveAndRotateTo(Transform targetTransform, float duration, Action onCompleted = null)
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
    }
}
