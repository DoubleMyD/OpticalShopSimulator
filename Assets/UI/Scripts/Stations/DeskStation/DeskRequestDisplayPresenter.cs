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
        private CustomerDeskStation m_deskStation;
        private BowlComponent m_bowl;
        private DeskTransactionManager m_transactionManager;

        private void Awake()
        {
            m_view = GetComponent<DeskRequestDisplayView>();
            m_deskStation = GetComponent<CustomerDeskStation>();

            m_transactionManager = m_deskStation.GetComponent<DeskTransactionManager>();
            m_bowl = m_deskStation.GetComponentInChildren<BowlComponent>();
        }

        private void OnEnable()
        {
            m_view.ActionButtonClicked += OnActionButtonClicked;

            m_bowl.OnItemCollectionChanged += HandleItemCollectionChanged;
            m_transactionManager.OnPurchaseReady += OnPurchaseReady;
            m_transactionManager.OnRequestActiveChanged += HandleRequestActiveChanged;
        }

        private void OnDisable()
        {
            m_view.ActionButtonClicked -= OnActionButtonClicked;

            m_bowl.OnItemCollectionChanged -= HandleItemCollectionChanged;
            m_transactionManager.OnPurchaseReady -= OnPurchaseReady;
            m_transactionManager.OnRequestActiveChanged -= HandleRequestActiveChanged;
        }

        #region Station & Interaction Handlers

        private void OnPurchaseReady()
        {
            m_view.Hide();
        }

        private void HandleRequestActiveChanged(CustomerRequest request)
        {
            if (!request.IsEmpty && m_deskStation.IsDeskBusy)
                RenderRequest(request);
            else
                m_view.Hide();
        }

        private void HandleItemCollectionChanged(string itemId, bool added)
        {
            if (m_deskStation != null && m_deskStation.IsDeskBusy)
            {
                RenderRequest(m_transactionManager.HasActiveRequest
                    ? m_transactionManager.ActiveRequest
                    : GetActiveRequest());
            }
        }

        private CustomerRequest GetActiveRequest()
        {
            var activeNPC = m_deskStation.CurrentCustomer;
            if (activeNPC != null)
            {
                var fsm = activeNPC.GetComponent<CustomerStateMachine>();
                if (fsm != null) return fsm.Request;
            }
            return default; //Returns a struct with type = RequestType.none (IsEmpty == true)
        }

        private void OnActionButtonClicked()
        {
            var npc = m_deskStation?.CurrentCustomer;
            if (npc == null) return;

            var handler = npc.GetComponent<NPCDispatchHandler>();
            var fsm = npc.GetComponent<CustomerStateMachine>();
            if (fsm == null || handler == null) return;

            var req = fsm.Request;
            switch (req.Type)
            {
                case RequestType.SnellenTest:
                    handler.DispatchToExamChair(false);
                    m_view.Hide();
                    break;
                case RequestType.FrameSale:
                    handler.DispatchToExamChair(true);
                    m_view.SetActionButton("", false);
                    break;
                case RequestType.RepairJob:
                    handler.DispatchToRepairBench();
                    m_view.Hide();
                    break;
            }
        }

        #endregion

        #region Presenter Binding Logic

        private void RenderRequest(CustomerRequest request)
        {
            Debug.Log($"[REQUEST] Rendering request: {request.Type}");
            m_view.Show();

            bool needsExam = false;
            var activeNPC = m_deskStation?.CurrentCustomer;
            if (request.Type == RequestType.FrameSale && activeNPC != null)
            {
                var fsm = activeNPC.GetComponent<CustomerStateMachine>();
                if (fsm != null && !fsm.HasCompletedEyeExam)
                {
                    needsExam = true;
                }
            }

            string typeString = request.Type switch
            {
                RequestType.SnellenTest => "Eye Exam",
                RequestType.FrameSale => "Frame + Lenses",
                RequestType.RepairJob => "Repair Job",
                RequestType.AccessoryPurchase => "Accessory",
                _ => "Unknown"
            };
            m_view.SetTypeLabel(typeString);

            int total = request.Type switch
            {
                RequestType.FrameSale => 1,
                RequestType.AccessoryPurchase => 1,
                _ => 0
            };

            int collected = 0;
            if (m_bowl != null)
            {
                if (request.Type == RequestType.FrameSale)
                {
                    string expectedGlassesId = $"glasses_{request.FrameItemId}_{request.LensItemId}";
                    bool hasGlasses = m_bowl.CollectedItems.ContainsKey(expectedGlassesId) || m_bowl.CollectedItems.ContainsKey("glasses_assembled");
                    collected = hasGlasses ? 1 : 0;
                }
                else
                {
                    collected = m_bowl.CollectedItems.Count;
                }
            }

            if (total > 0)
                m_view.SetStatusBadge($"{collected}/{total}", true);
            else
                m_view.SetStatusBadge(string.Empty, false);

            string detailText = request.Type switch
            {
                RequestType.SnellenTest => $"Target Prescription: {-request.TargetPrescriptionValue:F1}D",
                RequestType.RepairJob => $"Repair Fee: {request.ExpectedRevenue:C}",
                RequestType.FrameSale => needsExam ? "Requires Eye Exam First" : ShowMeasuredPrescription(request) ?? CheckStockLive(request),
                _ => CheckStockLive(request)
            };
            m_view.SetPrimaryDetailLabel(detailText);

            m_view.ClearItemList();
            switch (request.Type)
            {
                case RequestType.FrameSale:
                    string assembledId = $"glasses_{request.FrameItemId}_{request.LensItemId}";
                    bool hasGlassesItem = m_bowl != null && (m_bowl.CollectedItems.ContainsKey(assembledId) || m_bowl.CollectedItems.ContainsKey("glasses_assembled"));
                    m_view.AddItemToView(assembledId, hasGlassesItem);
                    break;
                case RequestType.AccessoryPurchase:
                    m_view.AddItemToView(request.AccessoryItemId, m_bowl != null && m_bowl.CollectedItems.ContainsKey(request.AccessoryItemId));
                    break;
            }

            if (request.Type == RequestType.SnellenTest || needsExam)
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

        private string ShowMeasuredPrescription(CustomerRequest request)
        {
            if (request.MeasuredOD.Sphere == 0f && request.MeasuredOD.Cylinder == 0f && request.MeasuredOS.Sphere == 0f && request.MeasuredOS.Cylinder == 0f)
                return null;

            bool hasAstigmatism = Mathf.Abs(request.MeasuredOD.Cylinder) > 0.01f || Mathf.Abs(request.MeasuredOS.Cylinder) > 0.01f;
            if (hasAstigmatism)
            {
                string FormatAxis(float axis) => $"{(int)((axis + 5f) % 180):F0}°";
                return $"OD:{request.MeasuredOD.Sphere:+0.00;-0.00;0.00}/{request.MeasuredOD.Cylinder:+0.00;-0.00;0.00}@{FormatAxis(request.MeasuredOD.Axis)} — OS {request.MeasuredOS.Sphere:+0.00;-0.00;0.00}/{request.MeasuredOS.Cylinder:+0.00;-0.00;0.00}@{FormatAxis(request.MeasuredOS.Axis)}";
            }

            return $"OD:{request.MeasuredOD.Sphere:+0.00;-0.00;0.00} D — OS:{request.MeasuredOS.Sphere:+0.00;-0.00;0.00} D";
        }

        #endregion
    }
}
