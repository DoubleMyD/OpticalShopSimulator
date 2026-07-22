using System;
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

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
        }

        /// <summary>
        /// Commands the customer to move to a specific position.
        /// </summary>
        public void MoveTo(Vector3 destination)
        {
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

        public bool IsWalking => agent.velocity.sqrMagnitude > 0.01f;
    }
}
