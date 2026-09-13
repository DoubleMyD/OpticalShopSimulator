using Blocks.Gameplay.Pickup;
using Blocks.Gameplay.Stations.CustomerDesk;
using Blocks.Gameplay.Stations.Placement;
using UnityEngine;

namespace Blocks.Gameplay.Stations.ExamChair
{
    /// <summary>
    /// Pickable physical GameObject representing a generated Prescription Ticket.
    /// Produced by ExamChairStation upon completing a Snellen Eye Test,
    /// carried by the player and inserted into LensCutterStation.
    /// </summary>
    [DisallowMultipleComponent]
    public class PrescriptionTicketItem : PickableObject
    {
        [Header("Ticket Data")]
        [SerializeField] private PrescriptionTicket ticketData;

        public PrescriptionTicket Data => ticketData;

        public const string ITEM_ID = "prescription_ticket";

        public void Initialize(PrescriptionTicket ticket)
        {
            ticketData = ticket;

            var proxy = GetComponent<ItemDataProxy>();
            if (proxy == null)
            {
                proxy = gameObject.AddComponent<ItemDataProxy>();
            }
            proxy.SetRuntimeId(ITEM_ID);

            gameObject.name = $"PrescriptionTicket_{ticket.MyopiaValue:F2}{(ticket.PerfectFit ? "_Perfect" : "")}";
        }

        public override string InteractionPromptText => $"Pick Up Prescription Ticket ({ticketData.MyopiaValue:F1}D{(ticketData.PerfectFit ? " Perfect" : "")})";
    }
}
