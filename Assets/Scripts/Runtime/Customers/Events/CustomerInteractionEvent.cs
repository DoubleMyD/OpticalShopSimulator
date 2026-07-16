using UnityEngine;
using Blocks.Gameplay.Core;

namespace Blocks.Gameplay.Customers.Events
{
    [System.Serializable]
    public struct CustomerInteractionPayload
    {
        public GameObject CustomerObj;
        public bool WasSuccessful;
    }

    /// <summary>
    /// Event used to broadcast when a station has finished interacting with a customer.
    /// Payload-driven so the AI remains completely decoupled from specific stations.
    /// </summary>
    [CreateAssetMenu(fileName = "CustomerInteractionEvent", menuName = "Events/Customer Interaction Event")]
    public class CustomerInteractionEvent : GameEvent<CustomerInteractionPayload>
    {
    }
}
