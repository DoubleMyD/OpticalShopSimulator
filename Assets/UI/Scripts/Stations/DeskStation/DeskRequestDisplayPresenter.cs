using Blocks.Gameplay.Core;
using Blocks.Gameplay.Customers;
using UnityEngine;

namespace Blocks.Gameplay.Stations.CustomerDesk
{
    [RequireComponent(typeof(DeskRequestDisplayView))]
    public class DeskRequestDisplayPresenter : MonoBehaviour
    {
        private DeskRequestDisplayView m_view;
        private BowlComponent m_bowl;
        private InteractionAddon m_interactionAddon;
        private Camera m_mainCamera;
        private bool m_lastGazeState;

        private void Awake()
        {
            m_mainCamera = Camera.main;
            m_view = GetComponent<DeskRequestDisplayView>();
            m_bowl = GetComponent<BowlComponent>();
            m_interactionAddon = FindAnyObjectByType<InteractionAddon>();
        }

        private void OnEnable()
        {
            m_view.ActionButtonClicked += OnActionButtonClicked;

            if (m_bowl != null)
            {
                m_bowl.CompletePurchase += OnBowlCompletePurchase;
                m_bowl.OnNPCActiveChanged += OnBowlNPCChanged;
            }
        }

        private void OnDisable()
        {
            m_view.ActionButtonClicked -= OnActionButtonClicked;

            if (m_bowl != null)
            {
                m_bowl.CompletePurchase -= OnBowlCompletePurchase;
                m_bowl.OnNPCActiveChanged -= OnBowlNPCChanged;
            }
        }

        #region Station & Interaction Handlers

        private void OnBowlNPCChanged(GameObject npc)
        {
            if (npc != null && m_bowl.IsBusy)
            {
                RenderRequest(m_bowl.ActiveRequest);
            }
            else
            {
                m_view.Hide();
            }
        }

        private void OnBowlCompletePurchase()
        {
            m_bowl?.ProcessAutoComplete();
        }

        private void OnActionButtonClicked()
        {
            Debug.Log("<color=lime>[Presenter]</color> Received ActionButtonClicked callback!");
        }

        #endregion

        #region Presenter Binding Logic

        private void RenderRequest(CustomerRequest request)
        {
            m_view.Show();

            string typeString = request.Type switch
            {
                RequestType.EyeExam => "Eye Exam",
                RequestType.FrameSale => "Frame + Lenses",
                RequestType.RepairJob => "Repair Job",
                RequestType.AccessoryPurchase => "Accessory",
                _ => "Unknown"
            };
            m_view.SetTypeLabel(typeString);

            int collected = m_bowl != null ? m_bowl.CollectedCount : 0;
            int total = request.Type switch
            {
                RequestType.FrameSale => 2,
                RequestType.AccessoryPurchase => 1,
                _ => 0
            };

            if (total > 0)
                m_view.SetStatusBadge($"{collected}/{total}", true);
            else
                m_view.SetStatusBadge(string.Empty, false);

            string detailText = request.Type switch
            {
                RequestType.EyeExam => $"Target Prescription: {-request.TargetPrescriptionValue:F1}D",
                RequestType.RepairJob => $"Repair Fee: {request.ExpectedRevenue:C}",
                _ => request.HasAllStock ? "All Items Available" : "Check Stock Shelves"
            };
            m_view.SetPrimaryDetailLabel(detailText);

            switch (request.Type)
            {
                case RequestType.EyeExam:
                    m_view.SetActionButton("Go to Exam Chair", true);
                    break;
                case RequestType.RepairJob:
                    m_view.SetActionButton("Go to Repair Bench", true);
                    break;
                default:
                    m_view.SetActionButton(string.Empty, false);
                    break;
            }
        }

        #endregion
    }
}