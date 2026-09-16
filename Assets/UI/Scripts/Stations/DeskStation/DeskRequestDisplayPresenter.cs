using Blocks.Gameplay.Core;
using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Inventory;
using UnityEngine;

namespace Blocks.Gameplay.Stations.CustomerDesk
{
    [RequireComponent(typeof(DeskRequestDisplayView))]
    public class DeskRequestDisplayPresenter : MonoBehaviour
    {
        private DeskRequestDisplayView m_view;
        private BowlComponent m_bowl;

        private void Awake()
        {
            m_view = GetComponent<DeskRequestDisplayView>();
            // BowlComponent lives on the desk station hierarchy (parent or sibling),
            // not necessarily on this exact GameObject — search parent chain.
            m_bowl = GetComponentInParent<BowlComponent>(includeInactive: true);
            if (m_bowl == null)
                m_bowl = GetComponentInChildren<BowlComponent>(includeInactive: true);
        }

        private void OnEnable()
        {
            m_view.ActionButtonClicked += OnActionButtonClicked;

            if (m_bowl != null)
            {
                m_bowl.CompletePurchase += OnBowlCompletePurchase;
                m_bowl.OnNPCActiveChanged += OnBowlNPCChanged;
                m_bowl.BowlItemAdded += OnBowlItemAdded;
            }
        }

        private void OnDisable()
        {
            m_view.ActionButtonClicked -= OnActionButtonClicked;

            if (m_bowl != null)
            {
                m_bowl.CompletePurchase -= OnBowlCompletePurchase;
                m_bowl.OnNPCActiveChanged -= OnBowlNPCChanged;
                m_bowl.BowlItemAdded -= OnBowlItemAdded;
            }
        }

        #region Station & Interaction Handlers

        private void OnBowlNPCChanged(GameObject npc)
        {
            if (m_bowl == null || m_bowl.IsBusy)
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

        private void OnBowlItemAdded(string itemId)
        {
            if (m_bowl != null && m_bowl.IsBusy)
                RenderRequest(m_bowl.ActiveRequest);
        }

        private void OnActionButtonClicked()
        {
            var npc = m_bowl?.GetActiveNPC();

            var handler = npc.GetComponent<NPCDispatchHandler>();

            var req = m_bowl.ActiveRequest;
            switch (req.Type)
            {
                case RequestType.EyeExam:
                    // EyeExam only: release the desk
                    handler.DispatchToExamChair(false);
                    break;
                case RequestType.FrameSale:
                    // FrameSale: reserve the desk so they can come back
                    handler.DispatchToExamChair(true);
                    break;
                case RequestType.RepairJob:
                    handler.DispatchToRepairBench();
                    break;
            }
        }

        #endregion

        #region Presenter Binding Logic

        private void RenderRequest(CustomerRequest request)
        {
            m_view.Show();

            bool needsExam = false;
            if (request.Type == RequestType.FrameSale && m_bowl != null)
            {
                var fsm = m_bowl.GetActiveNPC()?.GetComponent<CustomerStateMachine>();
                if (fsm != null && !fsm.HasCompletedEyeExam)
                {
                    needsExam = true;
                }
            }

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
                RequestType.FrameSale => needsExam ? "Requires Eye Exam First" : CheckStockLive(request),
                _ => CheckStockLive(request)
            };
            m_view.SetPrimaryDetailLabel(detailText);

            m_view.ClearItemList();
            switch (request.Type)
            {
                case RequestType.FrameSale:
                    m_view.AddItemToView(request.FrameItemId, m_bowl != null && m_bowl.HasCollectedItem(request.FrameItemId));
                    m_view.AddItemToView(request.LensItemId, m_bowl != null && m_bowl.HasCollectedItem(request.LensItemId));
                    break;
                case RequestType.AccessoryPurchase:
                    m_view.AddItemToView(request.AccessoryItemId, m_bowl != null && m_bowl.HasCollectedItem(request.AccessoryItemId));
                    break;
            }

            if (request.Type == RequestType.EyeExam || needsExam)
            {
                m_view.SetActionButton("Go to Exam Chair", true);
            }
            else if (request.Type == RequestType.RepairJob)
            {
                m_view.SetActionButton("Go to Repair Bench", true);
            }
            else
            {
                m_view.SetActionButton(string.Empty, false);
            }
        }

        private string CheckStockLive(CustomerRequest request)
        {
            var inv = InventoryManager.Instance;
            if (inv == null) return request.HasAllStock ? "All Items Available" : "Check Stock Shelves";

            bool hasStock = request.Type switch
            {
                RequestType.FrameSale => inv.HasStockOnShelf(request.FrameItemId) && inv.HasStockOnShelf(request.LensItemId),
                RequestType.AccessoryPurchase => inv.HasStockOnShelf(request.AccessoryItemId),
                _ => true
            };
            return hasStock ? "All Items Available" : "Check Stock Shelves";
        }

        #endregion
    }
}
