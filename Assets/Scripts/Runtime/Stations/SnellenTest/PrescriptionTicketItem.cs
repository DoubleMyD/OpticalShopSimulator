using Blocks.Gameplay.Pickup;
using Blocks.Gameplay.Stations.CustomerDesk;
using Blocks.Gameplay.Stations.Placement;
using UnityEngine;

namespace Blocks.Gameplay.Stations.SnellenTest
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

            string fitSuffix = ticket.PerfectFit ? "_PerfectFit" : "_SloppyFit";
            gameObject.name = $"PrescriptionTicket_OD_{ticket.MeasuredOD.Sphere:F2}_OS_{ticket.MeasuredOS.Sphere:F2}{fitSuffix}";
        }

        public override string InteractionPromptText
        {
            get
            {
                string grade = ticketData.PerfectFit ? " [Perfect Fit]" : " [Sloppy Fit]";
                if (Mathf.Abs(ticketData.MeasuredOD.Cylinder) > 0.01f || Mathf.Abs(ticketData.MeasuredOS.Cylinder) > 0.01f)
                {
                    return $"Pick Up Prescription Ticket (OD {ticketData.MeasuredOD.Sphere:+0.00;-0.00;0.00} D / OS {ticketData.MeasuredOS.Sphere:+0.00;-0.00;0.00} D{grade})";
                }
                return $"Pick Up Prescription Ticket (OD {ticketData.MeasuredOD.Sphere:+0.00;-0.00;0.00} D / OS {ticketData.MeasuredOS.Sphere:+0.00;-0.00;0.00} D{grade})";
            }
        }
    }
}
