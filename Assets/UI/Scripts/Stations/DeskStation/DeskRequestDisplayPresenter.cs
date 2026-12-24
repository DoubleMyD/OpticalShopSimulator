using Blocks.Gameplay.Core;
using Blocks.Gameplay.Customers;
using OpticalShop.Adapters.Composition;
using OpticalShop.Application.UI;
using OpticalShop.Domain.Economy;
using UnityEngine;
using DomainRepairTaskType = OpticalShop.Domain.Stations.Repair.RepairTaskType;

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

            m_transactionManager = m_deskStation != null ? m_deskStation.GetComponent<DeskTransactionManager>() : null;
            m_bowl = m_deskStation != null ? m_deskStation.GetComponentInChildren<BowlComponent>(includeInactive: true) : null;
        }

        private void OnEnable()
        {
            if (m_bowl != null)
                m_bowl.OnItemCollectionChanged += HandleItemCollectionChanged;

            if (m_transactionManager != null)
            {
                m_transactionManager.OnCheckoutReady += OnCheckoutReady;
                m_transactionManager.OnCheckoutCompleted += HandleCheckoutCompleted;
                m_transactionManager.OnRequestActiveChanged += HandleRequestActiveChanged;
            }
        }

        private void OnDisable()
        {
            if (m_bowl != null)
                m_bowl.OnItemCollectionChanged -= HandleItemCollectionChanged;

            if (m_transactionManager != null)
            {
                m_transactionManager.OnCheckoutReady -= OnCheckoutReady;
                m_transactionManager.OnCheckoutCompleted -= HandleCheckoutCompleted;
                m_transactionManager.OnRequestActiveChanged -= HandleRequestActiveChanged;
            }
        }

        #region Station & Interaction Handlers

        private void OnCheckoutReady()
        {
            if (m_deskStation != null && m_deskStation.IsDeskBusy)
            {
                RenderRequest(m_transactionManager != null && m_transactionManager.HasActiveRequest
                    ? m_transactionManager.ActiveRequest
                    : GetActiveRequest());
            }
        }

        private void HandleCheckoutCompleted(OpticalShop.Application.UseCases.Economy.ProcessSaleTransactionResult _, OpticalShop.Domain.Stations.CashRegister.CashRegisterSession __)
        {
            m_view?.Hide();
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
            return m_deskStation != null ? m_deskStation.ActiveRequest : default;
        }

        #endregion

        #region Presenter Binding Logic

        private void RenderRequest(CustomerRequest request)
        {
            Debug.Log($"[REQUEST] Rendering request: {request.Type}");
            m_view.Show();

            bool needsExam = false;
            var fsm = m_deskStation?.CurrentCustomerStateMachine;
            if (request.Type == RequestType.FrameSale && fsm != null && !fsm.HasCompletedEyeExam)
            {
                needsExam = true;
            }

            string typeString = request.Type switch
            {
                RequestType.FrameSale => UiStringKeys.CustomerServiceOptical,
                RequestType.RepairJob => UiStringKeys.CustomerServiceRepair,
                _ => UiStringKeys.CustomerSpeakerDefault
            };
            m_view.SetTypeLabel(typeString);

            int total = request.Type == RequestType.FrameSale ? 1 : 0;

            int collected = 0;
            if (m_bowl != null && request.Type == RequestType.FrameSale)
            {
                string expectedGlassesId = $"glasses_{request.FrameItemId}_{request.LensItemId}";
                bool hasGlasses = m_bowl.CollectedItems.ContainsKey(expectedGlassesId) || m_bowl.CollectedItems.ContainsKey("glasses_assembled");
                collected = hasGlasses ? 1 : 0;
            }

            if (total > 0)
                m_view.SetStatusBadge($"{collected}/{total}", true);
            else
                m_view.SetStatusBadge(string.Empty, false);

            string detailText = request.Type switch
            {
                RequestType.RepairJob => request.RepairCompleted
                    ? $"{UiStringKeys.StationDeskReadyForCheckout} (${request.RepairBaseFee:F2})"
                    : string.Format(UiStringKeys.CustomerStatusRepairFeeFormat, request.RepairBaseFee),
                RequestType.FrameSale => needsExam
                    ? (m_deskStation != null && m_deskStation.IsOrderPreFilledByTablet
                        ? $"{UiStringKeys.StationDeskOrderTabletTag} — {UiStringKeys.StationDeskNeedsExamFirst}"
                        : UiStringKeys.StationDeskNeedsExamFirst)
                    : ShowMeasuredPrescription(request) ?? CheckStockLive(request),
                _ => CheckStockLive(request)
            };
            m_view.SetPrimaryDetailLabel(detailText);

            m_view.ClearItemList();
            if (request.Type == RequestType.FrameSale)
            {
                if (!request.IsPendingFrontDeskOrder)
                {
                    string assembledId = $"glasses_{request.FrameItemId}_{request.LensItemId}";
                    bool hasGlassesItem = m_bowl != null && (m_bowl.CollectedItems.ContainsKey(assembledId) || m_bowl.CollectedItems.ContainsKey("glasses_assembled"));

                    if (!string.IsNullOrEmpty(request.FrameItemId))
                    {
                        m_view.AddItemToView(request.FrameItemId, hasGlassesItem, ResolveCatalogDisplayName(request.FrameItemId));
                    }

                    if (!string.IsNullOrEmpty(request.LensItemId))
                    {
                        m_view.AddItemToView(request.LensItemId, hasGlassesItem, ResolveCatalogDisplayName(request.LensItemId));
                    }

                    m_view.AddItemToView(UiIconKeys.ServiceOpticalRx, !needsExam, UiStringKeys.CustomerServiceOptical);
                }
                else
                {
                    m_view.AddItemToView(UiIconKeys.ServiceOpticalRx, false, UiStringKeys.CustomerServiceOptical);
                }
            }
            else if (request.Type == RequestType.RepairJob)
            {
                (string repairIconKey, string repairLabel) = ResolveRepairServiceDisplay(request.RepairTaskType);
                m_view.AddItemToView(repairIconKey, request.RepairCompleted, repairLabel);
            }
            else
            {
                m_view.SetEmptyState(UiStringKeys.StationDeskEmptyTitle, UiStringKeys.StationDeskNoItemsRequired);
            }

            if (m_deskStation != null && m_deskStation.CurrentMode == DeskInteractionMode.CheckoutRegister)
            {
                m_view.SetActionButton(UiStringKeys.PromptDeskOpenCheckout, true);
            }
            else if (m_deskStation != null && m_deskStation.CurrentMode == DeskInteractionMode.WaitingForGlasses)
            {
                m_view.SetActionButton(UiStringKeys.PromptDeskDropGlasses, true);
            }
            else if (m_deskStation != null && m_deskStation.CurrentMode == DeskInteractionMode.FrontDeskOrder)
            {
                m_view.SetActionButton(UiStringKeys.PromptDeskConfirmOrder, true);
            }
            else
            {
                m_view.SetActionButton(string.Empty, false);
            }
        }

        private static string ResolveCatalogDisplayName(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
                return string.Empty;

            var catalogProvider = GameCompositionRoot.Instance?.CatalogProvider;
            if (catalogProvider != null && catalogProvider.TryGetItem(itemId, out var domainItem) && !string.IsNullOrEmpty(domainItem.DisplayName))
                return domainItem.DisplayName;

            if (CatalogRegistry.TryGetItem(itemId, out var defaultItem) && !string.IsNullOrEmpty(defaultItem.DisplayName))
                return defaultItem.DisplayName;

            var stationEntry = GameCompositionRoot.Instance?.StationCatalog?.GetEntry(itemId);
            if (stationEntry != null && !string.IsNullOrEmpty(stationEntry.displayName))
                return stationEntry.displayName;

            return itemId;
        }

        private static (string iconKey, string label) ResolveRepairServiceDisplay(DomainRepairTaskType taskType)
        {
            switch (taskType)
            {
                case DomainRepairTaskType.BentFrame:
                    return (UiIconKeys.ServiceRepairBent, UiStringKeys.StationRepairTaskBentFrame);
                case DomainRepairTaskType.BrokenArm:
                    return (UiIconKeys.ServiceRepairArm, UiStringKeys.StationRepairTaskBrokenArm);
                case DomainRepairTaskType.LooseScrew:
                default:
                    return (UiIconKeys.ServiceRepairScrew, UiStringKeys.StationRepairTaskLooseScrew);
            }
        }

        private string CheckStockLive(CustomerRequest request)
        {
            var inv = GameCompositionRoot.Instance?.InventoryPort;
            if (inv == null)
                return request.HasAllStock ? UiStringKeys.StationDeskStockAvailable : UiStringKeys.StationDeskCheckStock;

            bool hasStock = request.Type != RequestType.FrameSale
                || (!request.IsPendingFrontDeskOrder
                    && inv.GetOnHandQuantity(request.FrameItemId) >= 1
                    && inv.GetOnHandQuantity(request.LensItemId) >= 1);
            return hasStock ? UiStringKeys.StationDeskStockAvailable : UiStringKeys.StationDeskCheckStock;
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
